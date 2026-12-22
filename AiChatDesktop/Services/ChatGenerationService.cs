using AiChatDesktop.Infrastructure;
using AiChatDesktop.Models;
using AiChatDesktop.Services.Interfaces;
using System.Windows;
using System.Windows.Threading;

namespace AiChatDesktop.Services;

/// <summary>
/// Отвечает за полный процесс потоковой генерации ответа ассистента.
/// </summary>
public sealed class ChatGenerationService
{
	private readonly ChatServiceFactory _chatServiceFactory;
	private readonly ISettingsService _settingsService;

	/// <summary>
	/// Инициализирует экземпляр типа <see cref="ChatGenerationService"/>.
	/// </summary>
	/// <param name="chatServiceFactory">Фабрика API-сервисов.</param>
	/// <param name="settingsService">Сервис настроек.</param>
	public ChatGenerationService(
		ChatServiceFactory chatServiceFactory,
		ISettingsService settingsService)
	{
		_chatServiceFactory = chatServiceFactory ?? throw new ArgumentNullException(nameof(chatServiceFactory));
		_settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
	}

	/// <summary>
	/// Выполняет потоковую генерацию и обновляет переданное сообщение.
	/// </summary>
	public async Task GenerateAsync(
		Chat chat,
		IReadOnlyList<Message> conversationHistory,
		Message assistantMessage,
		bool enableWebSearch,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(chat);
		ArgumentNullException.ThrowIfNull(conversationHistory);
		ArgumentNullException.ThrowIfNull(assistantMessage);

		var settings = _settingsService.Load();
		var chatService = _chatServiceFactory.GetService(chat.Provider);

		var stream = chatService.StreamMessageAsync(
			conversationHistory,
			chat.ModelId,
			settings.SystemPrompt,
			enableWebSearch,
			cancellationToken);

		var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

		using var updateBuffer = new MessageStreamUpdateBuffer(assistantMessage, dispatcher);

		await foreach (var chunk in stream.WithCancellation(cancellationToken))
		{
			cancellationToken.ThrowIfCancellationRequested();
			updateBuffer.Append(chunk);
		}

		updateBuffer.Complete();
	}
}