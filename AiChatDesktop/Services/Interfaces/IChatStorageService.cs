using AiChatDesktop.Models;

namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Сервис локального хранения чатов и сообщений.
/// </summary>
public interface IChatStorageService
{
    /// <summary>
    /// Возвращает все чаты, отсортированные по дате обновления (сначала новые).
    /// </summary>
    IReadOnlyList<Chat> GetAllChats();

    /// <summary>
    /// Возвращает чат по идентификатору или null, если не найден.
    /// </summary>
    Chat? GetChat(Guid chatId);

    /// <summary>
    /// Сохраняет новый или обновляет существующий чат.
    /// </summary>
    void SaveChat(Chat chat);

    /// <summary>
    /// Удаляет чат по идентификатору.
    /// </summary>
    void DeleteChat(Guid chatId);
}
