using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using System.Security;

namespace AiChatDesktop.Providers.Networking;

/// <summary>
/// Формирует сообщения для отправки API-провайдеру.
/// </summary>
internal static class RequestMessages
{
	#region Public
	/// <summary>
	/// Подготавливает историю сообщений для выбранного API.
	/// </summary>
	public static List<object> Build(
		IReadOnlyList<Message> history,
		string model,
		ChatEndpoint endpoint,
		AppSettings settings,
		IModelCapabilitiesService capabilities,
		IChatStorageService storage,
		CancellationToken token)
	{
		var anthropic = endpoint == ChatEndpoint.Anthropic;

		var provider = anthropic
			? ProviderType.Anthropic
			: ProviderType.OpenAiCompatible;

		var result = new List<object>(history.Count);

		var cacheUsed = false;

		for (var i = 0; i < history.Count; i++)
		{
			token.ThrowIfCancellationRequested();

			var message = history[i];

			var user = message.Role == MessageRole.User;

			var current = user && i == history.Count - 1;

			var blocks = new List<object>();

			var texts = new List<string>();

			var omitted = false;

			foreach (var file in message.Attachments)
			{
				token.ThrowIfCancellationRequested();

				if (!file.IsImage)
				{
					var name = SecurityElement.Escape(file.FileName);

					texts.Add(
						$"<file name=\"{name}\">\n{file.Content}\n</file>");

					continue;
				}

				if (!current)
				{
					omitted = true;
					continue;
				}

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

				blocks.Add(ImageBlock(
					file,
					message.ChatId,
					endpoint,
					storage,
					token));
			}

			if (omitted)
			{
				texts.Add("[Изображения из истории не переданы.]");
			}

			if (anthropic && texts.Count > 0)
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
			}

			if (!string.IsNullOrWhiteSpace(message.Text))
			{
				texts.Add(message.Text);
			}

			var text = string.Join("\n\n", texts);

			if (text.Length == 0 && blocks.Count == 0)
			{
				if (current)
				{
					throw new ApiException(
						"Сообщение не содержит текста или вложений.");
				}

				continue;
			}

			var role = user
				? "user"
				: "assistant";

			if (!anthropic && blocks.Count == 0)
			{
				result.Add(new
				{
					role,
					content = text
				});

				continue;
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
		CancellationToken token)
	{
		if (file.MediaType is not ("image/png" or "image/jpeg")
			|| file.ImageId is not Guid id)
		{
			throw new ApiException(
				"Некорректный формат изображения.");
		}

		var bytes = file.PendingImage
					?? storage.ReadImage(chatId, id);

		token.ThrowIfCancellationRequested();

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
	#endregion
}