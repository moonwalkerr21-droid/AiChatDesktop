using System.Runtime.CompilerServices;
using AiChatDesktop.Application.Context;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Application.Services
{
	/// <summary>
	/// Отвечает за потоковую генерацию ответов ассистента.
	/// </summary>
	public sealed class ChatGenerationService : IChatGenerationService
	{
		#region Data
		#region Fields
		private readonly IChatServiceFactory _chatServiceFactory;

		private readonly ISettingsService _settingsService;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует сервис потоковой генерации.
		/// </summary>
		/// <param name="chatServiceFactory">Фабрика API-сервисов.</param>
		/// <param name="settingsService">Сервис настроек.</param>
		public ChatGenerationService(
			IChatServiceFactory chatServiceFactory,
			ISettingsService settingsService
		)
		{
			_chatServiceFactory = chatServiceFactory
				?? throw new ArgumentNullException(nameof(chatServiceFactory));

			_settingsService = settingsService
				?? throw new ArgumentNullException(nameof(settingsService));
		}
		#endregion

		#region IChatGenerationService members
		/// <inheritdoc />
		public async IAsyncEnumerable<StreamChunk> GenerateAsync(
			Chat chat,
			IReadOnlyList<Message> conversationHistory,
			bool enableWebSearch,
			[EnumeratorCancellation] CancellationToken cancellationToken
		)
		{
			ArgumentNullException.ThrowIfNull(chat);
			ArgumentNullException.ThrowIfNull(conversationHistory);

			if (conversationHistory.Count == 0 || conversationHistory[^1].Role != MessageRole.User)
			{
				throw new ApiException("Ожидается сообщение пользователя.");
			}

			var settings = _settingsService.LoadProfile(chat.ProfileId);

			if (settings.ApiSource == ApiSourceType.CustomApi && settings.CustomApiFormat != chat.Provider)
			{
				throw new ApiException("Формат API профиля не совпадает с форматом чата.");
			}

			if (settings.ApiSource == ApiSourceType.ProxyApi
				&& !ProxyApiModelSupport.TryValidateModel(
					chat.ModelId,
					chat.Provider,
					out var errorMessage))
			{
				throw new ApiException(errorMessage);
			}

			var plan = await Task.Run(
				() => ContextPlanner.Build(
					conversationHistory.SkipLast(1).ToArray(),
					conversationHistory[^1],
					settings.SystemPrompt,
					chat.Context,
					cancellationToken),
				cancellationToken).ConfigureAwait(false);

			if (plan.Error != null)
			{
				throw new ApiException(plan.Error);
			}

			chat.LastInputTokens = null;
			chat.LastOutputTokens = null;

			var chatService = _chatServiceFactory.GetService(chat.Provider);

			var stream = chatService.StreamMessageAsync(
				plan.Messages,
				chat.ModelId,
				settings,
				enableWebSearch,
				cancellationToken);

			await foreach (var chunk in stream
				.WithCancellation(cancellationToken)
				.ConfigureAwait(false))
			{
				cancellationToken.ThrowIfCancellationRequested();

				if (chunk.Type == StreamChunkType.Usage)
				{
					chat.LastInputTokens = chunk.InputTokens ?? chat.LastInputTokens;
					chat.LastOutputTokens = chunk.OutputTokens ?? chat.LastOutputTokens;
					continue;
				}

				yield return chunk;
			}
		}
		#endregion
	}
}
