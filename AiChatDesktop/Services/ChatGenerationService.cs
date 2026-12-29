using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using System.Runtime.CompilerServices;

namespace AiChatDesktop.Services;

/// <summary>
/// Отвечает за потоковую генерацию ответов ассистента.
/// </summary>
public sealed class ChatGenerationService : IChatGenerationService
{
    #region Data
    private readonly IChatServiceFactory _chatServiceFactory;
    private readonly ISettingsService _settingsService;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует сервис потоковой генерации.
    /// </summary>
    /// <param name="chatServiceFactory">Фабрика API-сервисов.</param>
    /// <param name="settingsService">Сервис настроек.</param>
    public ChatGenerationService(
        IChatServiceFactory chatServiceFactory,
        ISettingsService settingsService)
    {
        _chatServiceFactory = chatServiceFactory
            ?? throw new ArgumentNullException(nameof(chatServiceFactory));

        _settingsService = settingsService
            ?? throw new ArgumentNullException(nameof(settingsService));
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public async IAsyncEnumerable<StreamChunk> GenerateAsync(
        Chat chat,
        IReadOnlyList<Message> conversationHistory,
        bool enableWebSearch,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(conversationHistory);

        var settings = _settingsService.Load();

        if (settings.ApiSource == ApiSourceType.ProxyApi
            && !ProxyApiModelSupport.TryValidateModel(
                chat.ModelId,
                chat.Provider,
                out var errorMessage))
        {
            throw new ApiException(errorMessage);
        }

        var chatService = _chatServiceFactory.GetService(chat.Provider);

        var stream = chatService.StreamMessageAsync(
            conversationHistory,
            chat.ModelId,
            settings.SystemPrompt,
            enableWebSearch,
            cancellationToken);

        await foreach (var chunk in stream
            .WithCancellation(cancellationToken)
            .ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();

            yield return chunk;
        }
    }
    #endregion
}