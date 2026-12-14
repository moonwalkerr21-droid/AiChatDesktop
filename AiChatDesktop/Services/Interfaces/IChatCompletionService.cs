using AiChatDesktop.Models;

namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Представляет сервис для генерации ответов через различные API.
/// </summary>
public interface IChatCompletionService
{
    /// <summary>
    /// Потоково отправляет диалог в API и возвращает текстовые дельты ответа ассистента.
    /// </summary>
    /// <param name="messages">Список сообщений диалога.</param>
    /// <param name="model">Технический идентификатор модели.</param>
    /// <param name="systemPrompt">Системный промпт.</param>
    /// <param name="cancellationToken">Токен отмены генерации.</param>
    /// <returns>Асинхронная последовательность текстовых фрагментов ответа.</returns>
    IAsyncEnumerable<StreamChunk> StreamMessageAsync(
        IReadOnlyList<Message> messages,
        string model,
        string? systemPrompt,
        CancellationToken cancellationToken);
}
