using AiChatDesktop.Models;

namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Сервис отправки запросов к Anthropic Messages API через шлюз с поддержкой SSE-стриминга.
/// </summary>
public interface IAnthropicChatService
{
    /// <summary>
    /// Потоково отправляет диалог в API и возвращает текстовые дельты ответа ассистента.
    /// </summary>
    /// <param name="messages">Список сообщений диалога.</param>
    /// <param name="model">Технический идентификатор модели.</param>
    /// <param name="systemPrompt">Системный промпт.</param>
    /// <param name="cancellationToken">Токен отмены генерации.</param>
    /// <returns>Асинхронная последовательность текстовых фрагментов ответа.</returns>
    IAsyncEnumerable<string> StreamMessageAsync(IReadOnlyList<Message> messages, string model, string? systemPrompt, CancellationToken cancellationToken);
}
