using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;

namespace AiChatDesktop.Services;

/// <summary>
/// Предоставляет операции изменения и сохранения истории чатов.
/// </summary>
public sealed class ChatHistoryService(
	IChatStorageService storage,
	ISettingsService settings,
	IModelCapabilitiesService capabilities) : IChatHistoryService
{
	#region Public
	/// <inheritdoc />
	public bool TryAppendMessage(
		Chat chat,
		Message message,
		out string? error)
	{
		if (!Validate(chat, message, out error))
		{
			return false;
		}

		chat.Messages.Add(message);

		if (TrySaveChat(chat, out error))
		{
			return true;
		}

		chat.Messages.RemoveAt(chat.Messages.Count - 1);

		return false;
	}

	/// <inheritdoc />
	public bool TryReplaceFromMessage(
		Chat chat,
		Guid messageId,
		Message replacement,
		out string? error)
	{
		var index = chat.Messages.FindIndex(
			message => message.Id == messageId);

		if (index < 0
			|| replacement.ChatId != chat.Id
			|| replacement.Id != messageId)
		{
			error = "Сообщение не найдено или относится к другому чату.";

			return false;
		}

		var original = chat.Messages[index];

		if (original.Role != MessageRole.User
			|| replacement.Role != MessageRole.User)
		{
			error = "Редактировать можно только сообщения пользователя.";

			return false;
		}

		replacement.Attachments = [.. original.Attachments];

		if (!Validate(chat, replacement, out error))
		{
			return false;
		}

		var tail = chat.Messages.GetRange(
			index,
			chat.Messages.Count - index);

		chat.Messages.RemoveRange(
			index,
			tail.Count);

		chat.Messages.Add(replacement);

		if (TrySaveChat(chat, out error))
		{
			return true;
		}

		chat.Messages.RemoveAt(index);

		chat.Messages.AddRange(tail);

		return false;
	}

	/// <inheritdoc />
	public bool TrySaveChat(
		Chat chat,
		out string? error)
	{
		try
		{
			storage.SaveChat(chat);

			error = null;

			return true;
		}
		catch (Exception ex)
		{
			error = ex is StorageException
				? ex.Message
				: $"Ошибка записи истории: {ex.Message}";

			return false;
		}
	}

	/// <inheritdoc />
	public bool TryRemoveMessage(
		Chat chat,
		Guid messageId,
		out string? error)
	{
		var index = chat.Messages.FindIndex(
			message => message.Id == messageId);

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
	#endregion

	#region Private
	/// <summary>
	/// Проверяет возможность отправки вложений выбранной модели.
	/// </summary>
	private bool Validate(
		Chat chat,
		Message message,
		out string? error)
	{
		error = null;

		if (!message.Attachments.Any(
				attachment => attachment.IsImage))
		{
			return true;
		}

		try
		{
			var config = settings.Load();

			if (message.ChatId != chat.Id
				|| message.Role != MessageRole.User)
			{
				error = "Изображение должно принадлежать сообщению пользователя в этом чате.";
			}
			else if (config.ApiSource == ApiSourceType.CustomApi
					 && config.CustomApiFormat != chat.Provider)
			{
				error = "Формат своего API не совпадает с форматом чата.";
			}
			else if (!capabilities.SupportsVision(
						 chat.ModelId,
						 chat.Provider,
						 config.ApiSource))
			{
				error = $"Для модели «{chat.ModelId}» не настроен Vision. Уберите изображение или выберите другую модель.";
			}
		}
		catch (Exception ex)
		{
			error = $"Не удалось проверить поддержку изображений: {ex.Message}";
		}

		return error is null;
	}
	#endregion
}