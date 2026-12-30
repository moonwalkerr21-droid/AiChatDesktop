using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces;

/// <summary>
/// Предоставляет операции потоковой генерации ответов ассистента.
/// </summary>
public interface IChatGenerationService
{
    /// <summary>
    /// Выполняет потоковую генерацию ответа.
    /// </summary>
    /// <param name="chat">Текущий чат.</param>
    /// <param name="conversationHistory">История сообщений.</param>
    /// <param name="enableWebSearch">Признак включённого веб-поиска.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Поток фрагментов ответа модели.</returns>
    IAsyncEnumerable<StreamChunk> GenerateAsync(
        Chat chat,
        IReadOnlyList<Message> conversationHistory,
        bool enableWebSearch,
        CancellationToken cancellationToken);
}