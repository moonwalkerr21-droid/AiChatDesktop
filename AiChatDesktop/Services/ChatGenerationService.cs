using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Context;
using AiChatDesktop.Services.Interfaces;
using System.Runtime.CompilerServices;

namespace AiChatDesktop.Services;

public sealed class ChatGenerationService(
    IChatServiceFactory factory,
    ISettingsService settingsService) : IChatGenerationService
{
    public async IAsyncEnumerable<StreamChunk> GenerateAsync(
        Chat chat, IReadOnlyList<Message> conversationHistory, bool enableWebSearch,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (conversationHistory.Count == 0 || conversationHistory[^1].Role != MessageRole.User)
        {
            throw new ApiException("Ожидается сообщение пользователя.");
        }

        var settings = settingsService.Load();
        if (settings.ApiSource == ApiSourceType.ProxyApi
            && !ProxyApiModelSupport.TryValidateModel(chat.ModelId, chat.Provider, out var error))
        {
            throw new ApiException(error);
        }

        var options = chat.Context;
        var plan = await Task.Run(() => ContextPlanner.Build(
            conversationHistory.SkipLast(1).ToArray(), conversationHistory[^1],
            settings.SystemPrompt, options, cancellationToken), cancellationToken);

        if (plan.Error != null)
        {
            throw new ApiException(plan.Error);
        }

        var service = factory.GetService(chat.Provider);
        chat.LastInputTokens = chat.LastOutputTokens = null;
        var stream = service.StreamMessageAsync(plan.Messages, chat.ModelId,
            settings.SystemPrompt, enableWebSearch, cancellationToken);

        await foreach (var chunk in stream.WithCancellation(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (chunk.Type == StreamChunkType.Usage)
            {
                chat.LastInputTokens = chunk.InputTokens ?? chat.LastInputTokens;
                chat.LastOutputTokens = chunk.OutputTokens ?? chat.LastOutputTokens;
                continue;
            }

            yield return chunk;
        }
    }
}
