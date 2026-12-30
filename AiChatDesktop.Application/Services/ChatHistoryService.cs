using AiChatDesktop.Application.Context;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Application.Services
{
	/// <summary>
	/// Предоставляет операции изменения и сохранения истории чатов.
	/// </summary>
	public sealed class ChatHistoryService : IChatHistoryService
	{
		#region Data
		#region Fields
		private readonly IChatStorageService _storage;

		private readonly ISettingsService _settings;

		private readonly IModelCapabilitiesService _capabilities;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует новый экземпляр типа <see cref="ChatHistoryService" />.
		/// </summary>
		/// <param name="storage">Хранилище истории чатов.</param>
		/// <param name="settings">Сервис настроек профилей.</param>
		/// <param name="capabilities">Сервис проверки возможностей модели.</param>
		public ChatHistoryService(
			IChatStorageService storage,
			ISettingsService settings,
			IModelCapabilitiesService capabilities
		)
		{
			_storage = storage
				?? throw new ArgumentNullException(nameof(storage));
			_settings = settings
				?? throw new ArgumentNullException(nameof(settings));
			_capabilities = capabilities
				?? throw new ArgumentNullException(nameof(capabilities));
		}
		#endregion

		#region Private
		/// <summary>
		/// Проверяет возможность отправки вложений выбранной модели.
		/// </summary>
		private bool Validate(
			Chat chat,
			IReadOnlyList<Message> history,
			Message message,
			out string? error
		)
		{
			error = null;

			try
			{
				var config = _settings.LoadProfile(chat.ProfileId);

				if (message.ChatId != chat.Id
					|| message.Role != MessageRole.User)
				{
					error = "Сообщение не принадлежит текущему чату.";
				}
				else if (config.ApiSource == ApiSourceType.CustomApi
					&& config.CustomApiFormat != chat.Provider)
				{
					error = "Формат своего API не совпадает с форматом чата.";
				}
				else if (string.IsNullOrWhiteSpace(config.ApiKey))
				{
					error = $"Укажите API-ключ в профиле «{config.ProfileName}».";
				}
				else if (config.ApiSource == ApiSourceType.ProxyApi
					&& !ProxyApiModelSupport.TryValidateModel(chat.ModelId, chat.Provider, out var reason))
				{
					error = reason;
				}
				else if (message.Attachments.Any(attachment => attachment.IsImage)
					&& !_capabilities.SupportsVision(
						chat.ModelId,
						chat.Provider,
						config.ApiSource))
				{
					error = $"Для модели «{chat.ModelId}» не настроен Vision. Уберите изображение или выберите другую модель.";
				}
				else
				{
					error = ContextPlanner.Build(
						history,
						message,
						config.SystemPrompt,
						chat.Context,
						requiredOnly: true).Error;
				}
			}
			catch (Exception ex)
			{
				error = $"Не удалось проверить запрос: {ex.Message}";
			}

			return error is null;
		}
		#endregion

		#region IChatHistoryService members
		/// <inheritdoc />
		public bool TryAppendMessage(
			Chat chat,
			Message message,
			out string? error
		)
		{
			if (!Validate(chat, chat.Messages, message, out error))
			{
				return false;
			}

			chat.Messages.Add(message);

			if (TrySaveChat(chat, out error, chat.Messages.Count - 1))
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
			out string? error
		)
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

			if (!Validate(chat, chat.Messages.GetRange(0, index), replacement, out error))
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

			if (TrySaveChat(chat, out error, index))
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
			out string? error,
			int firstChanged = 0
		)
		{
			try
			{
				_storage.SaveChat(chat, firstChanged);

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
			out string? error
		)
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

			if (TrySaveChat(chat, out error, index))
			{
				return true;
			}

			chat.Messages.Insert(index, message);

			return false;
		}
		#endregion
	}
}
