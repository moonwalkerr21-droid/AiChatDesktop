using AiChatDesktop.Models;

namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Сервис локального хранения чатов, сообщений и изображений.
/// </summary>
public interface IChatStorageService
{
	/// <summary>
	/// Возвращает все чаты, отсортированные по дате обновления.
	/// </summary>
	IReadOnlyList<Chat> GetAllChats();

	/// <summary>
	/// Возвращает чат по идентификатору.
	/// </summary>
	Chat? GetChat(Guid chatId);

	/// <summary>
	/// Сохраняет новый или обновляет существующий чат.
	/// </summary>
	void SaveChat(Chat chat);

	/// <summary>
	/// Удаляет чат вместе с принадлежащими ему изображениями.
	/// </summary>
	void DeleteChat(Guid chatId);

	/// <summary>
	/// Возвращает бинарные данные изображения из файлового хранилища.
	/// </summary>
	/// <param name="chatId">Идентификатор чата.</param>
	/// <param name="imageId">Идентификатор изображения.</param>
	/// <returns>Бинарные данные изображения.</returns>
	byte[] ReadImage(Guid chatId, Guid imageId);
}