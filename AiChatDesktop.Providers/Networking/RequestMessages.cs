using System.Security;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Providers.Networking
{
	/// <summary>
	/// Формирует сообщения для отправки API-провайдеру.
	/// </summary>
	internal static class RequestMessages
	{
		#region Public
		/// <summary>
		/// Подготавливает историю сообщений для выбранного API.
		/// </summary>
		/// <param name="history">История сообщений.</param>
		/// <param name="model">Идентификатор модели.</param>
		/// <param name="endpoint">Конечная точка API.</param>
		/// <param name="settings">Настройки подключения.</param>
		/// <param name="capabilities">Сервис проверки возможностей моделей.</param>
		/// <param name="storage">Хранилище чатов.</param>
		/// <param name="cancellationToken">Токен отмены.</param>
		public static List<object> Build(
			IReadOnlyList<Message> history,
			string model,
			ChatEndpoint endpoint,
			AppSettings settings,
			IModelCapabilitiesService capabilities,
			IChatStorageService storage,
			CancellationToken cancellationToken
		)
		{
			var anthropic = endpoint == ChatEndpoint.Anthropic;

			var provider = anthropic
				? ProviderType.Anthropic
				: ProviderType.OpenAiCompatible;

			var result = new List<object>(history.Count);

			var cacheUsed = false;

			for (var i = 0; i < history.Count; i++)
			{
				cancellationToken.ThrowIfCancellationRequested();

				var message = history[i];

				var isUser = message.Role == MessageRole.User;

				var isCurrent = isUser && i == history.Count - 1;

				var (blocks, texts) = ReadAttachments(
					message,
					isCurrent,
					model,
					provider,
					endpoint,
					settings,
					capabilities,
					storage,
					cancellationToken);

				if (anthropic && texts.Count > 0)
				{
					cacheUsed = AddAttachmentText(message, texts, blocks, cacheUsed);
				}

				if (!string.IsNullOrWhiteSpace(message.Text))
				{
					texts.Add(message.Text);
				}

				var text = string.Join("\n\n", texts);

				if (text.Length == 0 && blocks.Count == 0)
				{
					if (isCurrent)
					{
						throw new ApiException(
							"Сообщение не содержит текста или вложений.");
					}

					continue;
				}

				var role = isUser
					? "user"
					: "assistant";

				AddMessage(result, blocks, text, role, endpoint);
			}

			return result;
		}
		#endregion

		#region Private
		/// <summary>
		/// Формирует блок изображения для конкретного API.
		/// </summary>
		private static object ImageBlock(
			Attachment file,
			Guid chatId,
			ChatEndpoint endpoint,
			IChatStorageService storage,
			CancellationToken cancellationToken
		)
		{
			if (file.MediaType is not ("image/png" or "image/jpeg")
				|| file.ImageId is not Guid id)
			{
				throw new ApiException(
					"Некорректный формат изображения.");
			}

			var bytes = file.PendingImage
				?? storage.ReadImage(chatId, id);

			cancellationToken.ThrowIfCancellationRequested();

			if (bytes.Length is <= 0 or > Attachment.MaxImageBytes
				|| bytes.Length != file.SizeBytes)
			{
				throw new ApiException(
					"Размер изображения не совпадает с данными вложения.");
			}

			if (endpoint == ChatEndpoint.Anthropic)
			{
				return new
				{
					type = "image",
					source = new
					{
						type = "base64",
						media_type = file.MediaType,
						data = bytes
					}
				};
			}

			var url = $"data:{file.MediaType};base64,{Convert.ToBase64String(bytes)}";

			return endpoint == ChatEndpoint.Responses
				? new
				{
					type = "input_image",
					image_url = url
				}
				: new
				{
					type = "image_url",
					image_url = new
					{
						url
					}
				};
		}

		private static bool AddAttachmentText(
			Message message,
			List<string> texts,
			List<object> blocks,
			bool cacheUsed
		)
		{
			var files = string.Join("\n\n", texts);

			if (!cacheUsed
				&& message.Attachments.Any(
					attachment => !attachment.IsImage))
			{
				blocks.Add(new
					{
						type = "text",
						text = files,
						cache_control = new
						{
							type = "ephemeral"
						}
					});

				cacheUsed = true;
			}
			else
			{
				blocks.Add(new
					{
						type = "text",
						text = files
					});
			}

			texts.Clear();
			return cacheUsed;
		}

		private static void AddMessage(
			List<object> result,
			List<object> blocks,
			string text,
			string role,
			ChatEndpoint endpoint
		)
		{
			var anthropic = endpoint == ChatEndpoint.Anthropic;
			if (!anthropic && blocks.Count == 0)
			{
				result.Add(new
					{
						role,
						content = text
					});

				return;
			}

			if (text.Length > 0)
			{
				var type = endpoint == ChatEndpoint.Responses
					? "input_text"
					: "text";

				blocks.Insert(
					anthropic ? blocks.Count : 0,
					new
					{
						type,
						text
					});
			}

			result.Add(new
				{
					role,
					content = blocks
				});
		}

		private static void EnsureVision(
			IModelCapabilitiesService capabilities,
			string model,
			ProviderType provider,
			AppSettings settings
		)
		{
			if (!capabilities.SupportsVision(
				model,
				provider,
				settings.ApiSource)
				|| (settings.ApiSource == ApiSourceType.CustomApi
					&& settings.CustomApiFormat != provider))
			{
				throw new ApiException(
					$"Для модели «{model}» и выбранного API не настроен Vision.");
			}
		}

		private static (List<object> Blocks, List<string> Texts) ReadAttachments(
			Message message,
			bool isCurrent,
			string model,
			ProviderType provider,
			ChatEndpoint endpoint,
			AppSettings settings,
			IModelCapabilitiesService capabilities,
			IChatStorageService storage,
			CancellationToken cancellationToken
		)
		{
			var blocks = new List<object>();

			var texts = new List<string>();

			var omitted = false;

			foreach (var file in message.Attachments)
			{
				cancellationToken.ThrowIfCancellationRequested();

				if (!file.IsImage)
				{
					var name = SecurityElement.Escape(file.FileName);

					texts.Add(
						$"<file name=\"{name}\">\n{file.Content}\n</file>");

					continue;
				}

				if (!isCurrent)
				{
					omitted = true;
					continue;
				}

				EnsureVision(capabilities, model, provider, settings);

				blocks.Add(ImageBlock(
					file,
					message.ChatId,
					endpoint,
					storage,
					cancellationToken));
			}

			if (omitted)
			{
				texts.Add("[Изображения из истории не переданы.]");
			}

			return (blocks, texts);
		}
		#endregion
	}
}
