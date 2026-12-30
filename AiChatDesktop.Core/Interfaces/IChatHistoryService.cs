using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces;

/// <summary>
/// Предоставляет операции изменения и сохранения истории чатов.
/// </summary>
public interface IChatHistoryService
{
    /// <summary>
    /// Добавляет сообщение в чат и сохраняет изменения.
    /// </summary>
    bool TryAppendMessage(
        Chat chat,
        Message message,
        out string? error);

    /// <summary>
    /// Заменяет сообщение и удаляет последующую историю.
    /// </summary>
    bool TryReplaceFromMessage(
        Chat chat,
        Guid messageId,
        Message replacement,
        out string? error);

    /// <summary>
    /// Сохраняет текущее состояние чата.
    /// </summary>
    bool TrySaveChat(
        Chat chat,
        out string? error,
        int firstChanged = 0);

    /// <summary>
    /// Удаляет сообщение и сохраняет изменения.
    /// </summary>
    bool TryRemoveMessage(
        Chat chat,
        Guid messageId,
        out string? error);
}
