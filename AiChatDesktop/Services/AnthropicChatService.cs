using AiChatDesktop.Infrastructure;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Dto;
using AiChatDesktop.Models.Dto.Anthropic;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace AiChatDesktop.Services;

public class AnthropicChatService : IChatCompletionService
{
    private const string TextDeltaType = "text_delta";
    private const string ThinkingDeltaType = "thinking_delta";
    private const string ContentBlockDeltaEvent = "content_block_delta";
    private const int MaxTokens = 8192;

    private readonly HttpClient _httpClient;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<AnthropicChatService> _logger;

    public AnthropicChatService(
        HttpClient httpClient,
        ISettingsService settingsService,
        ILogger<AnthropicChatService> logger)
    {
        _httpClient = httpClient;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async IAsyncEnumerable<StreamChunk> StreamMessageAsync(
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
            var chunk = TryExtractChunk(streamEvent);
            if (chunk is not null)
            {
                yield return chunk;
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

        if (model.Contains("claude-opus-4-6", StringComparison.OrdinalIgnoreCase) ||
            model.Contains("claude-sonnet-4-6", StringComparison.OrdinalIgnoreCase) ||
            model.Contains("claude-opus-5", StringComparison.OrdinalIgnoreCase))
        {
            request.Thinking = new AnthropicThinking { Type = "adaptive" };
            request.OutputConfig = new AnthropicOutputConfig { Effort = "medium" };
            request.ReasoningEffort = "medium";
        }
        else if (model.Contains("claude-3-7", StringComparison.OrdinalIgnoreCase) ||
                 model.Contains("claude-opus-4", StringComparison.OrdinalIgnoreCase) ||
                 model.Contains("claude-sonnet-4", StringComparison.OrdinalIgnoreCase) ||
                 model.Contains("claude-haiku-4", StringComparison.OrdinalIgnoreCase))
        {
            request.Thinking = new AnthropicThinking { Type = "enabled", BudgetTokens = 4096 };
        }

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

    /// <summary>
    /// Извлекает чанк из SSE-события.
    /// </summary>
    private static StreamChunk? TryExtractChunk(StreamEvent streamEvent)
    {
        if (string.IsNullOrWhiteSpace(streamEvent.Data))
        {
            return null;
        }

        try
        {
            if (streamEvent.EventType == ContentBlockDeltaEvent)
            {
                using var document = JsonDocument.Parse(streamEvent.Data);
                if (!document.RootElement.TryGetProperty("delta", out var delta))
                {
                    return null;
                }

                if (!delta.TryGetProperty("type", out var typeElement))
                {
                    return null;
                }

                var type = typeElement.GetString();

                if (type == ThinkingDeltaType && delta.TryGetProperty("thinking", out var thinkingElement))
                {
                    var thinking = thinkingElement.GetString();
                    if (!string.IsNullOrEmpty(thinking))
                    {
                        return new StreamChunk { Type = StreamChunkType.Reasoning, Text = thinking };
                    }
                }
                else if (type == TextDeltaType && delta.TryGetProperty("text", out var textElement))
                {
                    var text = textElement.GetString();
                    if (!string.IsNullOrEmpty(text))
                    {
                        var xmlThinking = TryExtractXmlThinking(ref text);
                        if (xmlThinking != null)
                        {
                            return xmlThinking;
                        }
                        return new StreamChunk { Type = StreamChunkType.Content, Text = text };
                    }
                }
            }
            else
            {
                using var document = JsonDocument.Parse(streamEvent.Data);
                if (document.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    var delta = choices[0].GetProperty("delta");

                    if (delta.TryGetProperty("reasoning_content", out var reasoning) && !string.IsNullOrEmpty(reasoning.GetString()))
                    {
                        return new StreamChunk { Type = StreamChunkType.Reasoning, Text = reasoning.GetString() };
                    }

                    if (delta.TryGetProperty("content", out var content) && !string.IsNullOrEmpty(content.GetString()))
                    {
                        return new StreamChunk { Type = StreamChunkType.Content, Text = content.GetString() };
                    }
                }
            }
        }
        catch (JsonException) { }

        return null;
    }

    /// <summary>
    /// Извлекает размышления из XML-тегов <thinking>...</thinking>, если они пришли в обычном тексте.
    /// </summary>
    private static StreamChunk? TryExtractXmlThinking(ref string text)
    {
        const string openTag = "<thinking>";
        const string closeTag = "</thinking>";

        int start = text.IndexOf(openTag, StringComparison.OrdinalIgnoreCase);
        if (start == -1)
        {
            return null;
        }

        int end = text.IndexOf(closeTag, start, StringComparison.OrdinalIgnoreCase);
        if (end == -1)
        {
            return null;
        }

        string thinkingText = text.Substring(start + openTag.Length, end - (start + openTag.Length)).Trim();
        text = text.Remove(start, (end + closeTag.Length) - start).Trim();

        if (string.IsNullOrWhiteSpace(thinkingText))
        {
            return null;
        }

        return new StreamChunk { Type = StreamChunkType.Reasoning, Text = thinkingText };
    }
}