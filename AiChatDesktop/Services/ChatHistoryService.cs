using AiChatDesktop.Models;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;

namespace AiChatDesktop.Services;

/// <summary>
/// Операции над историей чатов.
/// Обеспечивает откат изменений в памяти при ошибках сохранения LiteDB.
/// </summary>
public sealed class ChatHistoryService
{
	private readonly IChatStorageService _storage;

	public ChatHistoryService(IChatStorageService storage)
	{
		_storage = storage ?? throw new ArgumentNullException(nameof(storage));
	}

	/// <summary>
	/// Добавляет сообщение и сохраняет обновлённый чат.
	/// При ошибке сохранения удаляет добавленное сообщение.
	/// </summary>
	public bool TryAppendMessage(
		Chat chat,
		Message message,
		out string? error)
	{
		ArgumentNullException.ThrowIfNull(chat);
		ArgumentNullException.ThrowIfNull(message);

		chat.Messages.Add(message);

		if (TrySaveChat(chat, out error))
		{
			return true;
		}

		chat.Messages.Remove(message);
		return false;
	}

	/// <summary>
	/// Заменяет указанное сообщение и удаляет всю последующую историю.
	/// Используется при редактировании пользовательского запроса.
	/// </summary>
	public bool TryReplaceFromMessage(
		Chat chat,
		Guid messageId,
		Message replacement,
		out string? error)
	{
		ArgumentNullException.ThrowIfNull(chat);
		ArgumentNullException.ThrowIfNull(replacement);

		if (replacement.ChatId != chat.Id)
		{
			error = "Сообщение относится к другому чату.";
			return false;
		}

		var index = chat.Messages.FindIndex(message => message.Id == messageId);

		if (index < 0)
		{
			error = "Редактируемое сообщение больше не существует.";
			return false;
		}

		if (replacement.Id != messageId)
		{
			error = "Идентификатор нового сообщения не совпадает с исходным.";
			return false;
		}

		var previousMessages = chat.Messages.ToList();

		chat.Messages.RemoveRange(index, chat.Messages.Count - index);
		chat.Messages.Add(replacement);

		if (TrySaveChat(chat, out error))
		{
			return true;
		}

		chat.Messages.Clear();
		chat.Messages.AddRange(previousMessages);

		return false;
	}

	/// <summary>
	/// Сохраняет текущее состояние чата.
	/// </summary>
	public bool TrySaveChat(Chat chat, out string? error)
	{
		ArgumentNullException.ThrowIfNull(chat);

		try
		{
			_storage.SaveChat(chat);
			error = null;
			return true;
		}
		catch (StorageException ex)
		{
			error = ex.Message;
			return false;
		}
		catch (Exception ex)
		{
			error = $"Не удалось сохранить историю чата: {ex.Message}";
			return false;
		}
	}

	/// <summary>
	/// Удаляет сообщение из истории в памяти и сохраняет изменения.
	/// При ошибке восстанавливает исходное состояние.
	/// </summary>
	public bool TryRemoveMessage(
		Chat chat,
		Guid messageId,
		out string? error)
	{
		ArgumentNullException.ThrowIfNull(chat);

		var index = chat.Messages.FindIndex(message => message.Id == messageId);

		if (index < 0)
		{
			error = null;
			return false;
		}

		var message = chat.Messages[index];
		chat.Messages.RemoveAt(index);

		if (TrySaveChat(chat, out error))
		{
			return true;
		}

		chat.Messages.Insert(index, message);
		return false;
	}
}