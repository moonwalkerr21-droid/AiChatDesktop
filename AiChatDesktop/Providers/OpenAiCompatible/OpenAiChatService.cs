using AiChatDesktop.Infrastructure;
using AiChatDesktop.Infrastructure.Networking;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Dto;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Providers.OpenAiCompatible.Dto;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace AiChatDesktop.Providers.OpenAiCompatible;

/// <summary>
/// Реализация <see cref="IChatCompletionService"/>.
/// </summary>
public class OpenAiChatService : IChatCompletionService
{
	#region Data
	private readonly HttpClient _httpClient;
	private readonly ISettingsService _settingsService;
	private readonly IModelCapabilitiesService _modelCapabilities;
	private readonly ILogger<OpenAiChatService> _logger;
	#endregion

	#region .ctor
	/// <summary>
	/// Инициализирует экземпляр типа <see cref="OpenAiChatService"/>.
	/// </summary>
	/// <param name="httpClient">HTTP клиент.</param>
	/// <param name="settingsService">Сервис настроек.</param>
	/// <param name="modelCapabilities">Сервис возможностей модели.</param>
	/// <param name="logger">Логгер.</param>
	public OpenAiChatService(
		HttpClient httpClient,
		ISettingsService settingsService,
		IModelCapabilitiesService modelCapabilities,
		ILogger<OpenAiChatService> logger)
	{
		_httpClient = httpClient;
		_settingsService = settingsService;
		_modelCapabilities = modelCapabilities;
		_logger = logger;
	}
	#endregion

	#region Public
	/// <inheritdoc />
	public async IAsyncEnumerable<StreamChunk> StreamMessageAsync(
		IReadOnlyList<Message> messages,
		string model,
		string? systemPrompt,
		bool enableWebSearch,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		var settings = _settingsService.Load();

		if (enableWebSearch
			&& !_modelCapabilities.SupportsWebSearch(model, ProviderType.OpenAiCompatible, settings.ApiSource))
		{
			throw new ApiException($"Веб-поиск не настроен для модели '{model}' и выбранного API-маршрута.");
		}

		if (enableWebSearch && settings.ApiSource == ApiSourceType.ProxyApi)
		{
			var chunks = StreamResponsesAsync(messages, model, systemPrompt, settings, cancellationToken).ConfigureAwait(false);

			await foreach (var chunk in chunks)
			{
				yield return chunk;
			}

			yield break;
		}

		var request = BuildChatCompletionsRequest(messages, model, systemPrompt, enableWebSearch);
		var url = BuildChatCompletionsUrl(settings);

		using var httpRequest = CreateChatCompletionsHttpRequest(url, settings.ApiKey, request);
		using var response = await SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
		var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

		var completed = false;
		await foreach (var streamEvent in SseParser.ParseAsync(stream, cancellationToken).ConfigureAwait(false))
		{
			if (streamEvent.Data == OpenAiConstants.DoneMarker)
			{
				completed = true;
				break;
			}

			if (IsErrorEvent(streamEvent, out var errorMessage))
			{
				throw new ApiException($"OpenAI-совместимый API вернул ошибку в потоке: {errorMessage}");
			}

			var chunks = TryExtractChatCompletionsChunks(streamEvent);
			foreach (var chunk in chunks)
			{
				yield return chunk;
			}

			if (HasChatCompletionsFinishReason(streamEvent))
			{
				completed = true;
				break;
			}
		}

		if (!completed && !cancellationToken.IsCancellationRequested)
		{
			throw new ApiException("Поток Chat Completions завершился до finish_reason или маркера [DONE]. Ответ может быть неполным.");
		}
	}
	#endregion

	#region Private
	/// <summary>
	/// Потоковое чтение ответа через Responses API.
	/// </summary>
	private async IAsyncEnumerable<StreamChunk> StreamResponsesAsync(
		IReadOnlyList<Message> messages,
		string model,
		string? systemPrompt,
		AppSettings settings,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		var request = BuildResponsesRequest(messages, model, systemPrompt, enableWebSearch: true);
		var url = BuildResponsesUrl(settings);

		using var httpRequest = CreateResponsesHttpRequest(url, settings.ApiKey, request);
		using var response = await SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
		var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

		var completed = false;
		await foreach (var streamEvent in SseParser.ParseAsync(stream, cancellationToken).ConfigureAwait(false))
		{
			var terminalType = GetResponsesEventType(streamEvent);

			if (terminalType == "response.completed")
			{
				completed = true;
				break;
			}

			if (terminalType == "response.failed")
			{
				throw new ApiException($"Responses API не смог завершить ответ: {GetApiErrorMessage(streamEvent)}");
			}

			if (terminalType == "response.incomplete")
			{
				throw new ApiException($"Responses API завершил ответ не полностью: {GetResponsesIncompleteReason(streamEvent)}");
			}

			if (terminalType == "error")
			{
				throw new ApiException($"Responses API вернул ошибку в потоке: {GetApiErrorMessage(streamEvent)}");
			}

			var chunk = TryExtractResponsesChunk(streamEvent);
			if (chunk is not null)
			{
				yield return chunk;
			}
		}

		if (!completed && !cancellationToken.IsCancellationRequested)
		{
			throw new ApiException("Поток Responses API завершился без события response.completed. Ответ может быть неполным.");
		}
	}

	private static OpenAiRequest BuildChatCompletionsRequest(IReadOnlyList<Message> messages, string model, string? systemPrompt, bool enableWebSearch)
	{
		var request = new OpenAiRequest
		{
			Model = model,
			Stream = true
		};

		if (!string.IsNullOrWhiteSpace(systemPrompt))
		{
			request.Messages.Add(new OpenAiMessage
			{
				Role = "system",
				Content = systemPrompt
			});
		}

		foreach (var message in messages)
		{
			request.Messages.Add(new OpenAiMessage
			{
				Role = message.Role == MessageRole.User ? "user" : "assistant",
				Content = BuildContentText(message)
			});
		}

		if (enableWebSearch)
		{
			request.Tools = new List<OpenAiTool>
			{
				new()
				{
					Type = "deepseek_web_search",
					Name = "deepseek_web_search"
				}
			};
		}

		return request;
	}

	private static string BuildChatCompletionsUrl(AppSettings settings)
	{
		if (settings.ApiSource == ApiSourceType.ProxyApi)
		{
			return ApiConstants.ProxyApiBaseUrl + OpenAiConstants.ChatPath;
		}

		if (!ApiBaseUrlValidator.TryNormalize(settings.BaseUrl, out var baseUrl, out var errorMessage))
		{
			throw new ApiException(errorMessage);
		}

		return baseUrl + OpenAiConstants.ChatPath;
	}

	private static HttpRequestMessage CreateChatCompletionsHttpRequest(string url, string apiKey, OpenAiRequest body)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, url);
		request.Headers.Add(ApiConstants.AuthorizationHeader, ApiConstants.BearerPrefix + apiKey);
		request.Content = JsonContent.Create(body);
		return request;
	}

	private IReadOnlyList<StreamChunk> TryExtractChatCompletionsChunks(StreamEvent streamEvent)
	{
		if (string.IsNullOrWhiteSpace(streamEvent.Data))
		{
			return Array.Empty<StreamChunk>();
		}

		try
		{
			using var document = JsonDocument.Parse(streamEvent.Data);
			if (document.RootElement.ValueKind != JsonValueKind.Object
				|| !document.RootElement.TryGetProperty("choices", out var choices)
				|| choices.ValueKind != JsonValueKind.Array
				|| choices.GetArrayLength() == 0)
			{
				return Array.Empty<StreamChunk>();
			}

			if (choices[0].ValueKind != JsonValueKind.Object)
			{
				return Array.Empty<StreamChunk>();
			}

			var delta = choices[0].TryGetProperty("delta", out var deltaElement)
				? deltaElement
				: default;

			if (delta.ValueKind != JsonValueKind.Object)
			{
				return Array.Empty<StreamChunk>();
			}

			var chunks = new List<StreamChunk>();
			var reasoning = GetStringProperty(delta, "reasoning_content") ?? GetStringProperty(delta, "reasoning");
			var content = GetStringProperty(delta, "content");

			if (!string.IsNullOrEmpty(reasoning))
			{
				chunks.Add(new StreamChunk
				{
					Type = StreamChunkType.Reasoning,
					Text = reasoning
				});
			}

			if (!string.IsNullOrEmpty(content))
			{
				chunks.Add(new StreamChunk
				{
					Type = StreamChunkType.Content,
					Text = content
				});
			}

			var refusal = GetStringProperty(delta, "refusal");
			if (!string.IsNullOrEmpty(refusal))
			{
				chunks.Add(new StreamChunk
				{
					Type = StreamChunkType.Content,
					Text = refusal
				});
			}

			return chunks;
		}
		catch (JsonException ex)
		{
			_logger.LogWarning(
				ex,
				"Пропущено SSE-событие Chat Completions с некорректным JSON (длина: {Length}).",
				streamEvent.Data.Length);
			throw new ApiException("Сервер прислал некорректное событие Chat Completions.", ex);
		}
	}

	private static bool HasChatCompletionsFinishReason(StreamEvent streamEvent)
	{
		if (string.IsNullOrWhiteSpace(streamEvent.Data))
		{
			return false;
		}

		try
		{
			using var document = JsonDocument.Parse(streamEvent.Data);
			if (document.RootElement.ValueKind != JsonValueKind.Object
				|| !document.RootElement.TryGetProperty("choices", out var choices)
				|| choices.ValueKind != JsonValueKind.Array)
			{
				return false;
			}

			foreach (var choice in choices.EnumerateArray())
			{
				var finishReason = GetStringProperty(choice, "finish_reason");
				if (!string.IsNullOrWhiteSpace(finishReason))
				{
					return true;
				}
			}
		}
		catch (JsonException) { }

		return false;
	}

	private static ResponsesRequest BuildResponsesRequest(IReadOnlyList<Message> messages, string model, string? systemPrompt, bool enableWebSearch)
	{
		var request = new ResponsesRequest
		{
			Model = model,
			Instructions = systemPrompt,
			Stream = true
		};

		foreach (var message in messages)
		{
			request.Input.Add(new ResponsesInputMessage
			{
				Role = message.Role == MessageRole.User ? "user" : "assistant",
				Content = BuildContentText(message)
			});
		}

		if (enableWebSearch)
		{
			request.Tools = new List<ResponsesTool>
			{
				new() { Type = "web_search" }
			};
		}

		return request;
	}

	private static string BuildResponsesUrl(AppSettings settings)
	{
		if (settings.ApiSource == ApiSourceType.ProxyApi)
		{
			return ApiConstants.ProxyApiBaseUrl + OpenAiConstants.ResponsesPath;
		}

		if (!ApiBaseUrlValidator.TryNormalize(settings.BaseUrl, out var baseUrl, out var errorMessage))
		{
			throw new ApiException(errorMessage);
		}

		return baseUrl + OpenAiConstants.ResponsesPath;
	}

	private static HttpRequestMessage CreateResponsesHttpRequest(string url, string apiKey, ResponsesRequest body)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, url);
		request.Headers.Add(ApiConstants.AuthorizationHeader, ApiConstants.BearerPrefix + apiKey);
		request.Content = JsonContent.Create(body);
		return request;
	}

	private StreamChunk? TryExtractResponsesChunk(StreamEvent streamEvent)
	{
		if (string.IsNullOrWhiteSpace(streamEvent.Data))
		{
			return null;
		}

		try
		{
			using var document = JsonDocument.Parse(streamEvent.Data);
			var root = document.RootElement;
			var type = GetStringProperty(root, "type") ?? streamEvent.EventType;

			if (type is "response.output_text.delta" or "response.refusal.delta")
			{
				var text = GetStringProperty(root, "delta");
				return string.IsNullOrEmpty(text)
					? null
					: new StreamChunk { Type = StreamChunkType.Content, Text = text };
			}

			if (type is "response.reasoning_text.delta" or "response.reasoning_summary_text.delta")
			{
				var text = GetStringProperty(root, "delta");
				return string.IsNullOrEmpty(text)
					? null
					: new StreamChunk { Type = StreamChunkType.Reasoning, Text = text };
			}
		}
		catch (JsonException ex)
		{
			if (streamEvent.EventType is "response.output_text.delta"
				or "response.refusal.delta"
				or "response.reasoning_text.delta"
				or "response.reasoning_summary_text.delta")
			{
				_logger.LogWarning(
					ex,
					"Responses API прислал некорректное событие {EventType} (длина: {Length}).",
					streamEvent.EventType,
					streamEvent.Data.Length);
				throw new ApiException("Responses API прислал некорректный фрагмент ответа.", ex);
			}
		}

		return null;
	}

	private static string? GetResponsesEventType(StreamEvent streamEvent)
	{
		if (string.IsNullOrWhiteSpace(streamEvent.Data))
		{
			return streamEvent.EventType;
		}

		try
		{
			using var document = JsonDocument.Parse(streamEvent.Data);
			return GetStringProperty(document.RootElement, "type") ?? streamEvent.EventType;
		}
		catch (JsonException)
		{
			return streamEvent.EventType;
		}
	}

	private static string GetApiErrorMessage(StreamEvent streamEvent)
	{
		if (TryParseJson(streamEvent.Data, out var document))
		{
			using (document)
			{
				var root = document.RootElement;
				if (TryGetNestedString(root, "response", "error", "message", out var responseMessage)
					|| TryGetNestedString(root, "error", "message", out responseMessage))
				{
					return responseMessage;
				}

				if (root.ValueKind == JsonValueKind.Object
					&& root.TryGetProperty("error", out var error))
				{
					if (error.ValueKind == JsonValueKind.String
						&& !string.IsNullOrWhiteSpace(error.GetString()))
					{
						return error.GetString()!;
					}

					if (error.ValueKind == JsonValueKind.Object)
					{
						var errorText = GetStringProperty(error, "message")
							?? GetStringProperty(error, "detail")
							?? GetStringProperty(error, "code")
							?? GetStringProperty(error, "type");
						if (!string.IsNullOrWhiteSpace(errorText))
						{
							return errorText;
						}
					}
				}

				var message = GetStringProperty(root, "message");
				if (!string.IsNullOrWhiteSpace(message))
				{
					return message;
				}

				var errorCode = GetStringProperty(root, "code")
					?? GetStringProperty(root, "type");
				if (!string.IsNullOrWhiteSpace(errorCode))
				{
					return errorCode;
				}
			}
		}

		return "причина не указана";
	}

	private static string GetResponsesIncompleteReason(StreamEvent streamEvent)
	{
		if (TryParseJson(streamEvent.Data, out var document))
		{
			using (document)
			{
				var root = document.RootElement;
				if (TryGetNestedString(root, "response", "incomplete_details", "reason", out var reason)
					|| TryGetNestedString(root, "incomplete_details", "reason", out reason))
				{
					return reason;
				}
			}
		}

		return "причина не указана";
	}

	private static bool IsErrorEvent(StreamEvent streamEvent, out string message)
	{
		message = string.Empty;
		if (string.Equals(streamEvent.EventType, "error", StringComparison.OrdinalIgnoreCase)
			|| string.Equals(GetResponsesEventType(streamEvent), "error", StringComparison.OrdinalIgnoreCase))
		{
			message = GetApiErrorMessage(streamEvent);
			return true;
		}

		if (TryParseJson(streamEvent.Data, out var document))
		{
			using (document)
			{
				if (document.RootElement.ValueKind == JsonValueKind.Object
					&& document.RootElement.TryGetProperty("error", out var error)
					&& error.ValueKind != JsonValueKind.Null
					&& error.ValueKind != JsonValueKind.False)
				{
					message = GetApiErrorMessage(streamEvent);
					return true;
				}
			}
		}

		return false;
	}

	private static bool TryParseJson(string json, out JsonDocument document)
	{
		try
		{
			document = JsonDocument.Parse(json);
			return true;
		}
		catch (JsonException)
		{
			document = null!;
			return false;
		}
	}

	private static bool TryGetNestedString(JsonElement element, string firstProperty, string secondProperty, out string value)
	{
		value = string.Empty;
		return element.ValueKind == JsonValueKind.Object
			&& element.TryGetProperty(firstProperty, out var first)
			&& first.ValueKind == JsonValueKind.Object
			&& first.TryGetProperty(secondProperty, out var second)
			&& second.ValueKind == JsonValueKind.String
			&& !string.IsNullOrWhiteSpace(value = second.GetString() ?? string.Empty);
	}

	private static bool TryGetNestedString(JsonElement element, string firstProperty, string secondProperty, string thirdProperty, out string value)
	{
		value = string.Empty;
		return element.ValueKind == JsonValueKind.Object
			&& element.TryGetProperty(firstProperty, out var first)
			&& first.ValueKind == JsonValueKind.Object
			&& first.TryGetProperty(secondProperty, out var second)
			&& second.ValueKind == JsonValueKind.Object
			&& second.TryGetProperty(thirdProperty, out var third)
			&& third.ValueKind == JsonValueKind.String
			&& !string.IsNullOrWhiteSpace(value = third.GetString() ?? string.Empty);
	}

	private static string? GetStringProperty(JsonElement element, string propertyName)
	{
		if (element.ValueKind == JsonValueKind.Object
			&& element.TryGetProperty(propertyName, out var property)
			&& property.ValueKind == JsonValueKind.String)
		{
			return property.GetString();
		}

		return null;
	}

	private static string BuildContentText(Message message)
	{
		var builder = new StringBuilder();

		foreach (var attachment in message.Attachments)
		{
			builder.AppendLine($"<file name=\"{attachment.FileName}\">");
			builder.AppendLine(attachment.Content);
			builder.AppendLine("</file>");
			builder.AppendLine();
		}

		if (!string.IsNullOrWhiteSpace(message.Text))
		{
			builder.AppendLine("Текст сообщения пользователя:");
			builder.Append(message.Text);
		}

		return builder.ToString();
	}

	private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var response = await _httpClient.SendAsync(
			request,
			HttpCompletionOption.ResponseHeadersRead,
			cancellationToken)
			.ConfigureAwait(false);

		if (response.IsSuccessStatusCode)
		{
			return response;
		}

		try
		{
			var errorPreview = await HttpContentPreviewReader.ReadPreviewAsync(
				response.Content,
				cancellationToken)
				.ConfigureAwait(false);

			_logger.LogError(
				"OpenAI-совместимый API вернул HTTP {StatusCode}. Тело ответа не записывается в лог.",
				(int)response.StatusCode);

			throw new ApiException(
				$"API вернул ошибку {(int)response.StatusCode}: {errorPreview}",
				(int)response.StatusCode);
		}
		finally
		{
			response.Dispose();
		}
	}
	#endregion
}