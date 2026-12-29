using AiChatDesktop.Infrastructure;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Providers.Anthropic.Infrastructure;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace AiChatDesktop.Providers;

/// <summary>
/// Читает потоковые ответы API-провайдеров.
/// </summary>
internal static class ChatStreamReader
{
	#region Public
	/// <summary>
	/// Преобразует SSE-события в фрагменты ответа приложения.
	/// </summary>
	public static async IAsyncEnumerable<StreamChunk> ReadAsync(
		HttpResponseMessage response,
		ChatEndpoint endpoint,
		[EnumeratorCancellation] CancellationToken token)
	{
		var stream = await response.Content
			.ReadAsStreamAsync(token)
			.ConfigureAwait(false);

        var finished = false;
        long cacheRead = 0, cacheWrite = 0;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        await using var events = SseParser.ParseAsync(stream, timeout.Token).GetAsyncEnumerator();
        while (true)
        {
            try
            {
                if (!await events.MoveNextAsync().ConfigureAwait(false)) break;
            }
            catch (OperationCanceledException) when (finished && !token.IsCancellationRequested)
            {
                break;
            }

            var item = events.Current;
            if (item.EventType == "ping")
            {
                continue;
            }

			if (item.Data.Trim() == "[DONE]"
				&& endpoint != ChatEndpoint.Responses)
			{
				foreach (var chunk in parser?.Complete() ?? [])
				{
					yield return chunk;
				}

				yield break;
			}

			using var document = Parse(item.Data);

			var root = document.RootElement;

			var type = Text(root, "type")
					   ?? item.EventType;

			var nested = Get(root, "response");

			var error = Get(root, "error");

			if (type is "error"
					or "response.failed"
					or "response.incomplete"
				|| item.EventType == "error"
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

            var usage = type switch
            {
                "message_start" => Get(Get(root, "message"), "usage"),
                "response.completed" => Get(nested, "usage"),
                _ => Get(root, "usage")
            };

            if (usage.ValueKind == JsonValueKind.Object)
            {
                long? Count(string key) => Get(usage, key) is { ValueKind: JsonValueKind.Number } n
                    && n.TryGetInt64(out var number) && number >= 0 ? number : null;

                var input = Count("input_tokens") ?? Count("prompt_tokens");
                if (endpoint == ChatEndpoint.Anthropic)
                {
                    cacheRead = Count("cache_read_input_tokens") ?? cacheRead;
                    cacheWrite = Count("cache_creation_input_tokens") ?? cacheWrite;
                    input += cacheRead + cacheWrite;
                }

                yield return new StreamChunk
                {
                    Type = StreamChunkType.Usage,
                    InputTokens = input,
                    OutputTokens = type == "message_start" ? null
                        : Count("output_tokens") ?? Count("completion_tokens")
                };
            }

            if (endpoint == ChatEndpoint.Responses)
            {
                if (type == "response.completed")
                {
                    yield break;
                }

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
					yield return new StreamChunk
					{
						Type = kind.Value,
						Text = value
					};
				}

				continue;
			}

			if (parser != null && type == "message_stop")
			{
				foreach (var chunk in parser.Complete())
				{
					yield return chunk;
				}

				yield break;
			}

			var choices = Get(root, "choices");

			var choice =
				choices.ValueKind == JsonValueKind.Array
				&& choices.GetArrayLength() > 0
					? choices[0]
					: default;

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

            if (parser == null && !string.IsNullOrWhiteSpace(Text(choice, "finish_reason")))
            {
                finished = true;
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
            }
        }

        token.ThrowIfCancellationRequested();
        if (finished)
        {
            yield break;
        }

        throw new ApiException($"Поток {endpoint} прерван. Ответ может быть неполным.");
    }

	#region Private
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
		string key)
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
		string key)
	{
		return Get(node, key) is
		{
			ValueKind: JsonValueKind.String
		} value
			? value.GetString()
			: null;
	}
	#endregion
}