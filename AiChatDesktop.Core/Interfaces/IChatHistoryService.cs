using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces
{
	/// <summary>
	/// Предоставляет операции изменения и сохранения истории чатов.
	/// </summary>
	public interface IChatHistoryService
	{
		/// <summary>
		/// Добавляет сообщение в чат и сохраняет изменения.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		/// <param name="message">Сообщение чата.</param>
		/// <param name="error">Описание ошибки при неудаче.</param>
		/// <returns>Признак успешного выполнения операции.</returns>
		bool TryAppendMessage(
			Chat chat,
			Message message,
			out string? error
		);

		/// <summary>
		/// Заменяет сообщение и удаляет последующую историю.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		/// <param name="messageId">Идентификатор сообщения.</param>
		/// <param name="replacement">Новая редакция сообщения.</param>
		/// <param name="error">Описание ошибки при неудаче.</param>
		/// <returns>Признак успешного выполнения операции.</returns>
		bool TryReplaceFromMessage(
			Chat chat,
			Guid messageId,
			Message replacement,
			out string? error
		);

		/// <summary>
		/// Сохраняет текущее состояние чата.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		/// <param name="error">Описание ошибки при неудаче.</param>
		/// <param name="firstChanged">Индекс первого изменённого сообщения.</param>
		/// <returns>Признак успешного выполнения операции.</returns>
		bool TrySaveChat(
			Chat chat,
			out string? error,
			int firstChanged = 0
		);

		/// <summary>
		/// Удаляет сообщение и сохраняет изменения.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		/// <param name="messageId">Идентификатор сообщения.</param>
		/// <param name="error">Описание ошибки при неудаче.</param>
		/// <returns>Признак успешного выполнения операции.</returns>
		bool TryRemoveMessage(
			Chat chat,
			Guid messageId,
			out string? error
		);
	}
}
