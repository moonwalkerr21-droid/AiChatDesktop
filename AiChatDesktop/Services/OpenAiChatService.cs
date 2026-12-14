using AiChatDesktop.Infrastructure;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Dto;
using AiChatDesktop.Models.Dto.OpenAi;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace AiChatDesktop.Services;

public class OpenAiChatService : IChatCompletionService
{
    private const string DoneMarker = "[DONE]";

    private readonly HttpClient _httpClient;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<OpenAiChatService> _logger;

    public OpenAiChatService(
        HttpClient httpClient,
        ISettingsService settingsService,
        ILogger<OpenAiChatService> logger)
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
            if (streamEvent.Data == DoneMarker)
            {
                yield break;
            }

            var chunk = TryExtractChunk(streamEvent);
            if (chunk is not null)
            {
                yield return chunk;
            }
        }
    }

    private static OpenAiRequest BuildRequest(IReadOnlyList<Message> messages, string model, string? systemPrompt)
    {
        var request = new OpenAiRequest { Model = model, Stream = true };

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            request.Messages.Add(new OpenAiMessage { Role = "system", Content = systemPrompt });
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
        return request;
    }

    private static string BuildContentText(Message message)
    {
        var builder = new StringBuilder();
        foreach (var attachment in message.Attachments)
        {
            builder.AppendLine($"<file name=\"{attachment.FileName}\">");
            builder.AppendLine(attachment.Content);
            builder.AppendLine("</file>\n");
        }
        if (!string.IsNullOrWhiteSpace(message.Text))
        {
            builder.AppendLine("Текст сообщения пользователя:");
            builder.Append(message.Text);
        }
        return builder.ToString();
    }

    private static string BuildUrl(string baseUrl)
    {
        var url = string.IsNullOrWhiteSpace(baseUrl) ? ApiConstants.DefaultOpenAiUrl : baseUrl;
        return url.TrimEnd('/') + ApiConstants.OpenAiChatPath;
    }

    private static HttpRequestMessage CreateHttpRequest(string url, string apiKey, OpenAiRequest body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add(ApiConstants.OpenAiHeaderAuthorization, ApiConstants.OpenAiBearerPrefix + apiKey);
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
        throw new ApiException($"API вернул ошибку {(int)response.StatusCode}: {errorBody}", (int)response.StatusCode);
    }

    private static StreamChunk? TryExtractChunk(StreamEvent streamEvent)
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
                    return new StreamChunk { Type = StreamChunkType.Reasoning, Text = delta.ReasoningContent };
                }

                if (!string.IsNullOrEmpty(delta.Reasoning))
                {
                    return new StreamChunk { Type = StreamChunkType.Reasoning, Text = delta.Reasoning };
                }

                if (!string.IsNullOrEmpty(delta.Content))
                {
                    return new StreamChunk { Type = StreamChunkType.Content, Text = delta.Content };
                }
            }
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}