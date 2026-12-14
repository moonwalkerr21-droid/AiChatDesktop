using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AiChatDesktop.Infrastructure;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Dto;
using AiChatDesktop.Models.Dto.Anthropic;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace AiChatDesktop.Services;

/// <summary>
/// Реализация <see cref="IChatCompletionService"/>.
/// </summary>
public class AnthropicChatService : IChatCompletionService
{
    private const string TextDeltaType = "text_delta";
    private const string ContentBlockDeltaEvent = "content_block_delta";
    private const int MaxTokens = 8192;

    private readonly HttpClient _httpClient;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<AnthropicChatService> _logger;

    /// <summary>
    /// Создает сервис с зависимостями.
    /// </summary>
    public AnthropicChatService(
        HttpClient httpClient,
        ISettingsService settingsService,
        ILogger<AnthropicChatService> logger)
    {
        _httpClient = httpClient;
        _settingsService = settingsService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<string> StreamMessageAsync(
        IReadOnlyList<Message> messages,
        string model,
        string? systemPrompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var settings = _settingsService.Load();
        var request = BuildRequest(messages, model, systemPrompt);
        var url = BuildUrl(settings.BaseUrl);

        using var httpRequest = CreateHttpRequest(url, settings.ApiKey, request);
        using var response = await SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);

        await foreach (var streamEvent in SseParser.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false))
        {
            var text = TryExtractTextDelta(streamEvent);
            if (text is not null)
            {
                yield return text;
            }
        }
    }

    private static AnthropicRequest BuildRequest(IReadOnlyList<Message> messages, string model, string? systemPrompt)
    {
        var request = new AnthropicRequest
        {
            Model = model,
            MaxTokens = MaxTokens,
            System = systemPrompt,
            Stream = true
        };

        foreach (var message in messages)
        {
            var content = BuildContent(message);
            request.Messages.Add(new AnthropicMessage
            {
                Role = message.Role == MessageRole.User ? "user" : "assistant",
                Content = content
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
                CacheControl = new CacheControl { Type = ApiConstants.AnthropicCacheControlEphemeral }
            });
        }

        if (!string.IsNullOrWhiteSpace(message.Text))
        {
            content.Add(new AnthropicContent { Type = "text", Text = $"Текст сообщения пользователя:\n{message.Text}" });
        }

        return content;
    }

    private static string BuildUrl(string baseUrl)
    {
        var url = string.IsNullOrWhiteSpace(baseUrl) ? ApiConstants.DefaultAnthropicUrl : baseUrl;
        return url.TrimEnd('/') + ApiConstants.AnthropicMessagesPath;
    }

    private static HttpRequestMessage CreateHttpRequest(string url, string apiKey, AnthropicRequest body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add(ApiConstants.AnthropicHeaderApiKey, apiKey);
        request.Headers.Add(ApiConstants.AnthropicHeaderVersion, ApiConstants.AnthropicVersion);
        request.Headers.Add(ApiConstants.AnthropicHeaderBeta, ApiConstants.AnthropicPromptCachingBeta);
        request.Content = JsonContent.Create(body);

        return request;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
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

    private static string? TryExtractTextDelta(StreamEvent streamEvent)
    {
        if (streamEvent.EventType != ContentBlockDeltaEvent)
        {
            return null;
        }

        using var document = JsonDocument.Parse(streamEvent.Data);
        if (!document.RootElement.TryGetProperty("delta", out var delta))
        {
            return null;
        }

        if (!delta.TryGetProperty("type", out var type) || type.GetString() != TextDeltaType)
        {
            return null;
        }

        return delta.TryGetProperty("text", out var text) ? text.GetString() : null;
    }
}
