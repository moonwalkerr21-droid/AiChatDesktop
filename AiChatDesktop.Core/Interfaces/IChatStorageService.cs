using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces
{
	/// <summary>
	/// Сервис локального хранения чатов, сообщений и изображений.
	/// </summary>
	public interface IChatStorageService
	{
		/// <summary>
		/// Возвращает заголовки чатов без сообщений, отсортированные по дате обновления.
		/// </summary>
		IReadOnlyList<Chat> GetAllChats();

		/// <summary>
		/// Возвращает чат по идентификатору.
		/// </summary>
		/// <param name="chatId">Идентификатор чата.</param>
		Chat? GetChat(Guid chatId);

		/// <summary>
		/// Сохраняет новый или обновляет существующий чат.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		/// <param name="firstChanged">Индекс первого изменённого сообщения.</param>
		void SaveChat(
			Chat chat,
			int firstChanged = 0
		);

		/// <summary>
		/// Сохраняет только заголовок, не затрагивая сообщения и вложения.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		void SaveHeader(Chat chat);

		/// <summary>
		/// Удаляет чат вместе с принадлежащими ему изображениями.
		/// </summary>
		/// <param name="chatId">Идентификатор чата.</param>
		void DeleteChat(Guid chatId);

		/// <summary>
		/// Возвращает бинарные данные изображения из файлового хранилища.
		/// </summary>
		/// <param name="chatId">Идентификатор чата.</param>
		/// <param name="imageId">Идентификатор изображения.</param>
		/// <returns>Бинарные данные изображения.</returns>
		byte[] ReadImage(
			Guid chatId,
			Guid imageId
		);
	}
}
