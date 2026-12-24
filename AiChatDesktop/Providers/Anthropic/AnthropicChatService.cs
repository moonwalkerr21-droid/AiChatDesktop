using AiChatDesktop.Infrastructure;
using AiChatDesktop.Infrastructure.Networking;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Dto;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Providers.Anthropic.Dto;
using AiChatDesktop.Providers.Anthropic.Infrastructure;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace AiChatDesktop.Providers.Anthropic;

/// <summary>
/// Реализация <see cref="IChatCompletionService"/>.
/// </summary>
public class AnthropicChatService : IChatCompletionService
{
	#region Data
	private const string TextDeltaType = "text_delta";
	private const string ThinkingDeltaType = "thinking_delta";
	private const string ContentBlockDeltaEvent = "content_block_delta";
	private const int MaxTokens = 8192;

	private readonly HttpClient _httpClient;
	private readonly ISettingsService _settingsService;
	private readonly IModelCapabilitiesService _modelCapabilities;
	private readonly ILogger<AnthropicChatService> _logger;
	#endregion

	#region .ctor
	/// <summary>
	/// Инициализирует экземпляр типа <see cref="AnthropicChatService"/>.
	/// </summary>
	/// <param name="httpClient">HTTP клиент.</param>
	/// <param name="settingsService">Сервис настроек.</param>
	/// <param name="modelCapabilities">Сервис возможностей модели.</param>
	/// <param name="logger">Логгер.</param>
	public AnthropicChatService(
		HttpClient httpClient,
		ISettingsService settingsService,
		IModelCapabilitiesService modelCapabilities,
		ILogger<AnthropicChatService> logger)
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

		if (enableWebSearch && !_modelCapabilities.SupportsWebSearch(model, ProviderType.Anthropic, settings.ApiSource))
		{
			throw new ApiException($"Веб-поиск не настроен для модели '{model}' и выбранного Anthropic API-маршрута.");
		}

		var request = BuildRequest(messages, model, systemPrompt, enableWebSearch);
		var url = BuildUrl(settings);

		using var httpRequest = CreateHttpRequest(url, settings.ApiKey, request);
		using var response = await SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
		var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

		var thinkingParser = new ThinkingTagStreamParser();
		var receivedTerminalEvent = false;

		await foreach (var streamEvent in SseParser.ParseAsync(stream, cancellationToken).ConfigureAwait(false))
		{
			_logger.LogDebug("Anthropic SSE event={EventType}, dataLength={DataLength}",
							 streamEvent.EventType,
							 streamEvent.Data.Length);

			var eventType = GetEventType(streamEvent);

			if (eventType == "error")
			{
				throw new ApiException($"Anthropic API вернул ошибку в потоке: {GetStreamErrorMessage(streamEvent)}");
			}

			if (eventType == "message_stop" || streamEvent.Data == "[DONE]")
			{
				receivedTerminalEvent = true;
				foreach (var finalChunk in thinkingParser.Complete())
				{
					yield return finalChunk;
				}

				break;
			}

			foreach (var chunk in ExtractChunks(streamEvent, thinkingParser))
			{
				yield return chunk;
			}
		}

		if (!receivedTerminalEvent && !cancellationToken.IsCancellationRequested)
		{
			throw new ApiException("Поток Anthropic завершился без события message_stop. Ответ может быть неполным.");
		}
	}
	#endregion

	#region Private
	private static AnthropicRequest BuildRequest(IReadOnlyList<Message> messages, string model, string? systemPrompt, bool enableWebSearch)
	{
		var request = new AnthropicRequest
		{
			Model = model,
			MaxTokens = MaxTokens,
			System = systemPrompt,
			Stream = true
		};

		if (model.Contains("claude-opus-4-6", StringComparison.OrdinalIgnoreCase)
			|| model.Contains("claude-sonnet-4-6", StringComparison.OrdinalIgnoreCase)
			|| model.Contains("claude-opus-5", StringComparison.OrdinalIgnoreCase))
		{
			request.Thinking = new AnthropicThinking
			{
				Type = "adaptive",
				Display = "summarized"
			};
			request.OutputConfig = new AnthropicOutputConfig { Effort = "medium" };
			request.ReasoningEffort = "medium";
		}
		else if (model.Contains("claude-3-7", StringComparison.OrdinalIgnoreCase)
				 || model.Contains("claude-opus-4", StringComparison.OrdinalIgnoreCase)
				 || model.Contains("claude-sonnet-4", StringComparison.OrdinalIgnoreCase)
				 || model.Contains("claude-haiku-4", StringComparison.OrdinalIgnoreCase))
		{
			request.Thinking = new AnthropicThinking
			{
				Type = "enabled",
				BudgetTokens = 4096
			};
		}

		if (enableWebSearch)
		{
			request.Tools = new List<AnthropicTool>
			{
				new()
				{
					Type = "web_search_20250305",
					Name = "web_search"
				}
			};
		}

		foreach (var message in messages)
		{
			request.Messages.Add(new AnthropicMessage
			{
				Role = message.Role == MessageRole.User ? "user" : "assistant",
				Content = BuildContent(message)
			});
		}

		return request;
	}

	private static List<AnthropicContent> BuildContent(Message message)
	{
		var content = new List<AnthropicContent>();

		foreach (var attachment in message.Attachments)
		{
			content.Add(new AnthropicContent
			{
				Type = "text",
				Text = $"<file name=\"{attachment.FileName}\">\n{attachment.Content}\n</file>",
				CacheControl = new CacheControl
				{
					Type = AnthropicConstants.CacheControlEphemeral
				}
			});
		}

		if (!string.IsNullOrWhiteSpace(message.Text))
		{
			content.Add(new AnthropicContent
			{
				Type = "text",
				Text = $"Текст сообщения пользователя:\n{message.Text}"
			});
		}

		return content;
	}

	private static string BuildUrl(AppSettings settings)
	{
		if (settings.ApiSource == ApiSourceType.ProxyApi)
		{
			return ApiConstants.ProxyApiBaseUrl + AnthropicConstants.ProxyMessagesPath;
		}

		if (!ApiBaseUrlValidator.TryNormalize(settings.BaseUrl, out var baseUrl, out var errorMessage))
		{
			throw new ApiException(errorMessage);
		}

		return baseUrl + AnthropicConstants.DirectMessagesPath;
	}

	private static HttpRequestMessage CreateHttpRequest(string url, string apiKey, AnthropicRequest body)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, url);
		request.Headers.Add(AnthropicConstants.HeaderApiKey, apiKey);
		request.Headers.Add(AnthropicConstants.HeaderVersion, AnthropicConstants.ApiVersion);

		var beta = AnthropicConstants.PromptCachingBeta;
		if (!string.IsNullOrWhiteSpace(body.Model)
			&& body.Model.Contains("claude-3-7", StringComparison.OrdinalIgnoreCase))
		{
			beta += "," + AnthropicConstants.InterleavedThinkingBeta;
		}

		request.Headers.Add(AnthropicConstants.HeaderBeta, beta);
		request.Content = JsonContent.Create(body);
		return request;
	}

	private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
										.ConfigureAwait(false);

		if (response.IsSuccessStatusCode)
		{
			return response;
		}

		try
		{
			var errorPreview = await HttpContentPreviewReader.ReadPreviewAsync(response.Content, cancellationToken)
															 .ConfigureAwait(false);

			_logger.LogError("Anthropic API вернул HTTP {StatusCode}. Тело ответа не записывается в лог.", (int)response.StatusCode);

			throw new ApiException($"Anthropic API вернул ошибку {(int)response.StatusCode}: {errorPreview}", (int)response.StatusCode);
		}
		finally
		{
			response.Dispose();
		}
	}

	private IReadOnlyList<StreamChunk> ExtractChunks(StreamEvent streamEvent, ThinkingTagStreamParser thinkingParser)
	{
		if (string.IsNullOrWhiteSpace(streamEvent.Data)
			|| streamEvent.EventType.Equals("ping", StringComparison.OrdinalIgnoreCase))
		{
			return Array.Empty<StreamChunk>();
		}

		try
		{
			using var document = JsonDocument.Parse(streamEvent.Data);
			var root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object)
			{
				return Array.Empty<StreamChunk>();
			}

			var eventType = GetStringProperty(root, "type") ?? streamEvent.EventType;

			if (eventType == ContentBlockDeltaEvent
				&& root.TryGetProperty("delta", out var delta)
				&& delta.ValueKind == JsonValueKind.Object)
			{
				var deltaType = GetStringProperty(delta, "type");
				if (deltaType == ThinkingDeltaType)
				{
					var thinking = GetStringProperty(delta, "thinking");
					if (string.IsNullOrEmpty(thinking))
					{
						return Array.Empty<StreamChunk>();
					}
					return new[]
					{
						new StreamChunk
						{
							Type = StreamChunkType.Reasoning,
							Text = thinking
						}
					};
				}

				if (deltaType == TextDeltaType)
				{
					var text = GetStringProperty(delta, "text");
					if (string.IsNullOrEmpty(text))
					{
						return Array.Empty<StreamChunk>();
					}

					return thinkingParser.Append(text);
				}
			}

			if (root.TryGetProperty("choices", out var choices)
				&& choices.ValueKind == JsonValueKind.Array
				&& choices.GetArrayLength() > 0
				&& choices[0].ValueKind == JsonValueKind.Object
				&& choices[0].TryGetProperty("delta", out var legacyDelta)
				&& legacyDelta.ValueKind == JsonValueKind.Object)
			{
				var result = new List<StreamChunk>();
				var reasoning = GetStringProperty(legacyDelta, "reasoning_content") ?? GetStringProperty(legacyDelta, "reasoning");
				var content = GetStringProperty(legacyDelta, "content");

				if (!string.IsNullOrEmpty(reasoning))
				{
					result.Add(new StreamChunk
					{
						Type = StreamChunkType.Reasoning,
						Text = reasoning
					});
				}

				if (!string.IsNullOrEmpty(content))
				{
					result.AddRange(thinkingParser.Append(content));
				}

				return result;
			}

			return Array.Empty<StreamChunk>();
		}
		catch (JsonException ex)
		{
			_logger.LogWarning(
				ex,
				"Пропущено SSE-событие Anthropic с некорректным JSON (event={EventType}, длина: {Length}).",
				streamEvent.EventType,
				streamEvent.Data.Length);

			if (streamEvent.EventType.Equals(ContentBlockDeltaEvent, StringComparison.OrdinalIgnoreCase))
			{
				throw new ApiException("Anthropic API прислал некорректное событие content_block_delta.", ex);
			}

			return Array.Empty<StreamChunk>();
		}
	}

	private static string GetEventType(StreamEvent streamEvent)
	{
		if (!string.IsNullOrWhiteSpace(streamEvent.Data))
		{
			try
			{
				using var document = JsonDocument.Parse(streamEvent.Data);
				return GetStringProperty(document.RootElement, "type") ?? streamEvent.EventType;
			}
			catch (JsonException) { }
		}

		return streamEvent.EventType;
	}

	private static string GetStreamErrorMessage(StreamEvent streamEvent)
	{
		try
		{
			using var document = JsonDocument.Parse(streamEvent.Data);
			var root = document.RootElement;

			if (root.ValueKind == JsonValueKind.Object
				&& root.TryGetProperty("error", out var error)
				&& error.ValueKind == JsonValueKind.Object)
			{
				var message = GetStringProperty(error, "message");
				var type = GetStringProperty(error, "type");
				if (!string.IsNullOrWhiteSpace(message))
				{
					return string.IsNullOrWhiteSpace(type) ? message : $"{type}: {message}";
				}

				if (!string.IsNullOrWhiteSpace(type))
				{
					return type;
				}
			}
		}
		catch (JsonException) { }

		return "причина не указана";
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
	#endregion
}