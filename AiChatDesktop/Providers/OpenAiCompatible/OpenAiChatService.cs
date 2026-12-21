using AiChatDesktop.Infrastructure;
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
/// Реализация <see cref="IChatCompletionService"/> для OpenAI-совместимых API.
/// При включённом веб-поиске через ProxyAPI использует Responses API.
/// </summary>
public class OpenAiChatService : IChatCompletionService
{
	private readonly HttpClient _httpClient;
	private readonly ISettingsService _settingsService;
	private readonly ILogger<OpenAiChatService> _logger;

	/// <summary>
	/// Создаёт сервис с зависимостями.
	/// </summary>
	public OpenAiChatService(
		HttpClient httpClient,
		ISettingsService settingsService,
		ILogger<OpenAiChatService> logger)
	{
		_httpClient = httpClient;
		_settingsService = settingsService;
		_logger = logger;
	}

	/// <inheritdoc />
	public async IAsyncEnumerable<StreamChunk> StreamMessageAsync(
		IReadOnlyList<Message> messages,
		string model,
		string? systemPrompt,
		bool enableWebSearch,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		var settings = _settingsService.Load();

		if (enableWebSearch && settings.ApiSource == ApiSourceType.ProxyApi)
		{
			await foreach (var chunk in StreamResponsesAsync(
				messages, model, systemPrompt, enableWebSearch, settings, cancellationToken))
			{
				yield return chunk;
			}
			yield break;
		}

		var request = BuildChatCompletionsRequest(messages, model, systemPrompt, enableWebSearch, settings);
		var url = BuildChatCompletionsUrl(settings);

		using var httpRequest = CreateChatCompletionsHttpRequest(url, settings.ApiKey, request);
		using var response = await SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);

		await foreach (var streamEvent in SseParser.ParseAsync(
			await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false),
			cancellationToken).ConfigureAwait(false))
		{
			if (streamEvent.Data == OpenAiConstants.DoneMarker)
			{
				yield break;
			}

			var chunk = TryExtractChatCompletionsChunk(streamEvent);
			if (chunk is not null)
			{
				yield return chunk;
			}
		}
	}

	/// <summary>
	/// Потоковое чтение ответа через Responses API (/v1/responses).
	/// </summary>
	private async IAsyncEnumerable<StreamChunk> StreamResponsesAsync(
		IReadOnlyList<Message> messages,
		string model,
		string? systemPrompt,
		bool enableWebSearch,
		AppSettings settings,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		var request = BuildResponsesRequest(messages, model, systemPrompt, enableWebSearch);
		var url = BuildResponsesUrl(settings);

		using var httpRequest = CreateResponsesHttpRequest(url, settings.ApiKey, request);
		using var response = await SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);

		await foreach (var streamEvent in SseParser.ParseAsync(
			await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false),
			cancellationToken).ConfigureAwait(false))
		{
			if (TryGetResponsesTerminal(streamEvent, out var terminalType, out var errorMessage))
			{
				if (terminalType == "response.failed")
				{
					throw new ApiException($"Responses API вернул ошибку: {errorMessage}");
				}
				yield break;
			}

			var chunk = TryExtractResponsesChunk(streamEvent);
			if (chunk is not null)
			{
				yield return chunk;
			}
		}
	}

	private static OpenAiRequest BuildChatCompletionsRequest(
		IReadOnlyList<Message> messages,
		string model,
		string? systemPrompt,
		bool enableWebSearch,
		AppSettings settings)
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
			var content = BuildContentText(message);
			request.Messages.Add(new OpenAiMessage
			{
				Role = message.Role == MessageRole.User ? "user" : "assistant",
				Content = content
			});
		}

		if (enableWebSearch
			&& settings.ApiSource == ApiSourceType.CustomApi
			&& model.Contains("deepseek", StringComparison.OrdinalIgnoreCase))
		{
			request.Tools = new List<OpenAiTool>
			{
				new OpenAiTool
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

		var baseUrl = settings.BaseUrl.TrimEnd('/');
		return baseUrl + OpenAiConstants.ChatPath;
	}

	private static HttpRequestMessage CreateChatCompletionsHttpRequest(
		string url,
		string apiKey,
		OpenAiRequest body)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, url);
		request.Headers.Add(
			ApiConstants.AuthorizationHeader,
			ApiConstants.BearerPrefix + apiKey);
		request.Content = JsonContent.Create(body);

		return request;
	}

	private static StreamChunk? TryExtractChatCompletionsChunk(StreamEvent streamEvent)
	{
		if (string.IsNullOrWhiteSpace(streamEvent.Data))
		{
			return null;
		}

		try
		{
			var chunk = JsonSerializer.Deserialize<OpenAiStreamChunk>(streamEvent.Data);
			if (chunk?.Choices?.Count > 0)
			{
				var delta = chunk.Choices[0].Delta;

				if (!string.IsNullOrEmpty(delta.ReasoningContent))
				{
					return new StreamChunk
					{
						Type = StreamChunkType.Reasoning,
						Text = delta.ReasoningContent
					};
				}

				if (!string.IsNullOrEmpty(delta.Reasoning))
				{
					return new StreamChunk
					{
						Type = StreamChunkType.Reasoning,
						Text = delta.Reasoning
					};
				}

				if (!string.IsNullOrEmpty(delta.Content))
				{
					return new StreamChunk
					{
						Type = StreamChunkType.Content,
						Text = delta.Content
					};
				}
			}

			return null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static ResponsesRequest BuildResponsesRequest(
		IReadOnlyList<Message> messages,
		string model,
		string? systemPrompt,
		bool enableWebSearch)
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
				new ResponsesTool { Type = "web_search" }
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

		var baseUrl = settings.BaseUrl.TrimEnd('/');
		return baseUrl + OpenAiConstants.ResponsesPath;
	}

	private static HttpRequestMessage CreateResponsesHttpRequest(
		string url,
		string apiKey,
		ResponsesRequest body)
	{
		var request = new HttpRequestMessage(HttpMethod.Post, url);
		request.Headers.Add(
			ApiConstants.AuthorizationHeader,
			ApiConstants.BearerPrefix + apiKey);
		request.Content = JsonContent.Create(body);

		return request;
	}

	/// <summary>
	/// Извлекает чанк из SSE-события Responses API.
	/// </summary>
	private static StreamChunk? TryExtractResponsesChunk(StreamEvent streamEvent)
	{
		if (string.IsNullOrWhiteSpace(streamEvent.Data))
		{
			return null;
		}

		try
		{
			using var document = JsonDocument.Parse(streamEvent.Data);
			if (!document.RootElement.TryGetProperty("type", out var typeElement))
			{
				return null;
			}

			var type = typeElement.GetString();

			if (type == "response.output_text.delta")
			{
				if (document.RootElement.TryGetProperty("delta", out var deltaElement))
				{
					var text = deltaElement.GetString();
					if (!string.IsNullOrEmpty(text))
					{
						return new StreamChunk
						{
							Type = StreamChunkType.Content,
							Text = text
						};
					}
				}
			}
			else if (type == "response.reasoning_text.delta"
					 || type == "response.reasoning_summary_text.delta")
			{
				if (document.RootElement.TryGetProperty("delta", out var deltaElement))
				{
					var text = deltaElement.GetString();
					if (!string.IsNullOrEmpty(text))
					{
						return new StreamChunk
						{
							Type = StreamChunkType.Reasoning,
							Text = text
						};
					}
				}
			}
		}
		catch (JsonException)
		{
		}

		return null;
	}

	/// <summary>
	/// Проверяет, является ли событие терминальным (completed / failed / incomplete).
	/// </summary>
	private static bool TryGetResponsesTerminal(
		StreamEvent streamEvent,
		out string? terminalType,
		out string? errorMessage)
	{
		terminalType = null;
		errorMessage = null;

		if (string.IsNullOrWhiteSpace(streamEvent.Data))
		{
			return false;
		}

		try
		{
			using var document = JsonDocument.Parse(streamEvent.Data);
			if (!document.RootElement.TryGetProperty("type", out var typeElement))
			{
				return false;
			}

			var type = typeElement.GetString();
			if (type == "response.completed"
				|| type == "response.failed"
				|| type == "response.incomplete")
			{
				terminalType = type;

				if (type == "response.failed"
					&& document.RootElement.TryGetProperty("error", out var errorElement))
				{
					if (errorElement.TryGetProperty("message", out var messageElement))
					{
						errorMessage = messageElement.GetString();
					}
					else
					{
						errorMessage = errorElement.ToString();
					}
				}

				return true;
			}
		}
		catch (JsonException)
		{
		}

		return false;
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

	private async Task<HttpResponseMessage> SendAsync(
		HttpRequestMessage request,
		CancellationToken cancellationToken)
	{
		var response = await _httpClient.SendAsync(
			request,
			HttpCompletionOption.ResponseHeadersRead,
			cancellationToken).ConfigureAwait(false);

		if (response.IsSuccessStatusCode)
		{
			return response;
		}

		var errorBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
		_logger.LogError("API вернул {StatusCode}: {Body}", (int)response.StatusCode, errorBody);

		throw new ApiException(
			$"API вернул ошибку {(int)response.StatusCode}: {errorBody}",
			(int)response.StatusCode);
	}
}