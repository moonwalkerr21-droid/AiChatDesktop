using System.Runtime.CompilerServices;
using System.Text.Json;
using AiChatDesktop.Core.Dto;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Providers.Networking;

namespace AiChatDesktop.Providers.Streaming
{
	/// <summary>
	/// Читает потоковые ответы API-провайдеров.
	/// </summary>
	internal sealed class ChatStreamReader
	{
		#region Data
		#region Fields
		private readonly ChatEndpoint _endpoint;

		private readonly ThinkingTagStreamParser? _parser;

		private readonly CancellationTokenSource _timeout;

		private long _cacheRead;

		private long _cacheWrite;

		private bool _finished;

		private bool _completed;
		#endregion
		#endregion

		#region .ctor
		private ChatStreamReader(
			ChatEndpoint endpoint,
			CancellationTokenSource timeout
		)
		{
			_endpoint = endpoint;
			_timeout = timeout ?? throw new ArgumentNullException(nameof(timeout));
			_parser = endpoint == ChatEndpoint.Anthropic ? new ThinkingTagStreamParser() : null;
		}
		#endregion

		#region Public
		/// <summary>
		/// Преобразует SSE-события в фрагменты ответа приложения.
		/// </summary>
		/// <param name="response">Ответ сервера.</param>
		/// <param name="endpoint">Конечная точка API.</param>
		/// <param name="cancellationToken">Токен отмены.</param>
		public static async IAsyncEnumerable<StreamChunk> ReadAsync(
			HttpResponseMessage response,
			ChatEndpoint endpoint,
			[EnumeratorCancellation] CancellationToken cancellationToken
		)
		{
			var stream = await response.Content
				.ReadAsStreamAsync(cancellationToken)
				.ConfigureAwait(false);

			using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
			{
				var reader = new ChatStreamReader(endpoint, timeout);
				await using (var events = SseParser.ParseAsync(stream, timeout.Token).GetAsyncEnumerator())
				{
					while (await reader.MoveNextAsync(events, cancellationToken).ConfigureAwait(false))
					{
						foreach (var chunk in reader.ReadEvent(events.Current))
						{
							yield return chunk;
						}

						if (reader._completed)
						{
							yield break;
						}
					}
				}

				cancellationToken.ThrowIfCancellationRequested();
				if (!reader._finished)
				{
					throw new ApiException($"Поток {endpoint} прерван. Ответ может быть неполным.");
				}
			}
		}
		#endregion

		#region Private
		private async ValueTask<bool> MoveNextAsync(
			IAsyncEnumerator<StreamEvent> events,
			CancellationToken cancellationToken
		)
		{
			try
			{
				return await events.MoveNextAsync().ConfigureAwait(false);
			}
			catch (OperationCanceledException) when (_finished && !cancellationToken.IsCancellationRequested)
			{
				return false;
			}
		}

		private IEnumerable<StreamChunk> ReadEvent(StreamEvent item)
		{
			if (item.EventType == "ping")
			{
				yield break;
			}

			if (_endpoint != ChatEndpoint.Responses && item.Data.Trim() == "[DONE]")
			{
				_completed = true;
				foreach (var chunk in _parser?.Complete() ?? [])
				{
					yield return chunk;
				}

				yield break;
			}

			using (var document = Parse(item.Data))
			{
				var root = document.RootElement;
				var type = Text(root, "type") ?? item.EventType;
				var nested = Get(root, "response");
				EnsureSuccess(root, nested, type, item.EventType, _endpoint);

				var usage = ReadUsage(GetUsage(root, nested, type), type);
				if (usage is not null)
				{
					yield return usage;
				}

				foreach (var chunk in ReadDelta(root, type))
				{
					yield return chunk;
				}
			}
		}

		private IEnumerable<StreamChunk> ReadDelta(
			JsonElement root,
			string type
		)
		{
			if (_endpoint == ChatEndpoint.Responses)
			{
				_completed = type == "response.completed";
				if (!_completed && ReadResponseDelta(root, type) is { } delta)
				{
					yield return delta;
				}

				yield break;
			}

			if (_parser is not null && type == "message_stop")
			{
				_completed = true;
				foreach (var chunk in _parser.Complete())
				{
					yield return chunk;
				}

				yield break;
			}

			var choices = Get(root, "choices");
			var choice = choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0
				? choices[0]
				: default;
			foreach (var chunk in ReadMessageDelta(root, choice, type, _parser))
			{
				yield return chunk;
			}

			if (_parser is null && !_finished && !string.IsNullOrWhiteSpace(Text(choice, "finish_reason")))
			{
				_finished = true;
				_timeout.CancelAfter(TimeSpan.FromSeconds(5));
			}
		}

		private StreamChunk? ReadUsage(
			JsonElement usage,
			string type
		)
		{
			if (usage.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			var input = Count(usage, "input_tokens") ?? Count(usage, "prompt_tokens");

			if (_endpoint == ChatEndpoint.Anthropic)
			{
				_cacheRead = Count(usage, "cache_read_input_tokens") ?? _cacheRead;
				_cacheWrite = Count(usage, "cache_creation_input_tokens") ?? _cacheWrite;
				input += _cacheRead + _cacheWrite;
			}

			return new StreamChunk
			{
				Type = StreamChunkType.Usage,
				InputTokens = input,
				OutputTokens = type == "message_start"
					? null
					: Count(usage, "output_tokens") ?? Count(usage, "completion_tokens")
			};
		}

		/// <summary>
		/// Извлекает счётчик провайдера без подмены пропущенного значения нулём.
		/// </summary>
		private static long? Count(
			JsonElement usage,
			string name
		)
		{
			var value = Get(usage, name);

			return value.ValueKind == JsonValueKind.Number
				&& value.TryGetInt64(out var number)
				&& number >= 0
				? number
				: null;
		}

		/// <summary>
		/// Разбирает JSON одного SSE-события.
		/// </summary>
		private static JsonDocument Parse(string data)
		{
			try
			{
				return JsonDocument.Parse(data);
			}
			catch (JsonException ex)
			{
				throw new ApiException(
					"Некорректный JSON в потоке ответа.",
					ex);
			}
		}

		/// <summary>
		/// Возвращает значение свойства JSON.
		/// </summary>
		private static JsonElement Get(
			JsonElement node,
			string key
		)
		{
			return node.ValueKind == JsonValueKind.Object
				&& node.TryGetProperty(key, out var value)
				? value
				: default;
		}

		/// <summary>
		/// Возвращает строковое значение свойства JSON.
		/// </summary>
		private static string? Text(
			JsonElement node,
			string key
		)
		{
			return Get(node, key) is
			{
				ValueKind: JsonValueKind.String
			} value
				? value.GetString()
				: null;
		}

		private static void EnsureSuccess(
			JsonElement root,
			JsonElement nested,
			string? type,
			string? eventType,
			ChatEndpoint endpoint
		)
		{
			var error = Get(root, "error");

			if (type is "error"
				or "response.failed"
				or "response.incomplete"
				|| eventType == "error"
				|| error.ValueKind is not (
					JsonValueKind.Undefined
					or JsonValueKind.Null
					or JsonValueKind.False))
			{
				var reason =
					Text(Get(nested, "error"), "message")
					?? Text(
						Get(nested, "incomplete_details"),
						"reason")
					?? Text(
						Get(root, "incomplete_details"),
						"reason")
					?? Text(error, "message")
					?? Text(error, "detail")
					?? Text(error, "code")
					?? Text(root, "error")
					?? Text(root, "message")
					?? Text(root, "code")
					?? type;

				throw new ApiException(
					$"Ошибка потока {endpoint}: {reason}");
			}
		}

		private static StreamChunk? ReadResponseDelta(
			JsonElement root,
			string? type
		)
		{
			var kind = type switch
			{
				"response.output_text.delta"
					or "response.refusal.delta" =>
					StreamChunkType.Content,

				"response.reasoning_text.delta"
					or "response.reasoning_summary_text.delta" =>
					StreamChunkType.Reasoning,

				_ => (StreamChunkType?)null
			};

			if (kind.HasValue
				&& Text(root, "delta") is { Length: > 0 } value)
			{
				return new StreamChunk
				{
					Type = kind.Value,
					Text = value
				};
			}

			return null;
		}

		private static IEnumerable<StreamChunk> ReadMessageDelta(
			JsonElement root,
			JsonElement choice,
			string? type,
			ThinkingTagStreamParser? parser
		)
		{
			string? reasoning;
			string? content;

			if (parser != null && type == "content_block_delta")
			{
				var delta = Get(root, "delta");

				var block = Text(delta, "type");

				reasoning = block == "thinking_delta"
					? Text(delta, "thinking")
					: null;

				content = block == "text_delta"
					? Text(delta, "text")
					: null;
			}
			else
			{
				var delta = Get(choice, "delta");

				reasoning = Text(delta, "reasoning_content")
					?? Text(delta, "reasoning");

				content = Text(delta, "content")
					+ Text(delta, "refusal");
			}

			if (!string.IsNullOrEmpty(reasoning))
			{
				yield return new StreamChunk
				{
					Type = StreamChunkType.Reasoning,
					Text = reasoning
				};
			}

			if (!string.IsNullOrEmpty(content))
			{
				if (parser == null)
				{
					yield return new StreamChunk
					{
						Type = StreamChunkType.Content,
						Text = content
					};
				}
				else
				{
					foreach (var chunk in parser.Append(content))
					{
						yield return chunk;
					}
				}
			}
		}

		private static JsonElement GetUsage(
			JsonElement root,
			JsonElement nested,
			string? type
		)
		{
			return type switch
			{
				"message_start" => Get(Get(root, "message"), "usage"),
				"response.completed" => Get(nested, "usage"),
				_ => Get(root, "usage")
			};
		}
		#endregion
	}
}
