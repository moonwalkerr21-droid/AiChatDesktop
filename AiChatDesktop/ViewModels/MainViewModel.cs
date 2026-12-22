using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Services;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Text.RegularExpressions;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// Корневая ViewModel главного окна.
/// Отвечает за UI-состояние, команды и координацию пользовательских сценариев.
/// Работа с историей и потоковой генерацией вынесена в отдельные сервисы.
/// </summary>
public partial class MainViewModel : ObservableObject
{
	private const int MinimumCodeBlockLines = 20;

	private static readonly Regex CodeBlockRegex = new(
		@"```(\w+)?\s*\n(.*?)```",
		RegexOptions.Singleline | RegexOptions.Compiled);

	private readonly ChatHistoryService _chatHistoryService;
	private readonly ChatGenerationService _chatGenerationService;
	private readonly ISettingsService _settingsService;
	private readonly IFileDialogService _fileDialog;

	private CancellationTokenSource? _generationCts;
	private Chat? _currentChat;

	[ObservableProperty]
	private bool _isGenerating;

	[ObservableProperty]
	private string? _errorMessage;

	[ObservableProperty]
	private bool _hasActiveChat;

	public SidebarViewModel Sidebar { get; }

	public ChatFeedViewModel ChatFeed { get; }

	public PromptInputViewModel PromptInput { get; }

	public CodePanelViewModel CodePanel { get; }

	public event EventHandler? SettingsRequested;

	public event EventHandler? NewChatDialogRequested;

	public MainViewModel(
		ChatServiceFactory chatServiceFactory,
		IChatStorageService storage,
		ISettingsService settingsService,
		IFileDialogService fileDialog,
		SidebarViewModel sidebar,
		ChatFeedViewModel chatFeed,
		PromptInputViewModel promptInput,
		CodePanelViewModel codePanel)
	{
		ArgumentNullException.ThrowIfNull(chatServiceFactory);
		ArgumentNullException.ThrowIfNull(storage);
		ArgumentNullException.ThrowIfNull(settingsService);
		ArgumentNullException.ThrowIfNull(fileDialog);
		ArgumentNullException.ThrowIfNull(sidebar);
		ArgumentNullException.ThrowIfNull(chatFeed);
		ArgumentNullException.ThrowIfNull(promptInput);
		ArgumentNullException.ThrowIfNull(codePanel);

		_chatHistoryService = new ChatHistoryService(storage);
		_chatGenerationService = new ChatGenerationService(
			chatServiceFactory,
			settingsService);

		_settingsService = settingsService;
		_fileDialog = fileDialog;

		Sidebar = sidebar;
		ChatFeed = chatFeed;
		PromptInput = promptInput;
		CodePanel = codePanel;

		WireEvents();
		SelectFirstChatIfAny();
	}

	#region Initialization and navigation

	private void WireEvents()
	{
		Sidebar.ChatSelected += OnChatSelected;

		Sidebar.NewChatRequested += (_, _) =>
			NewChatDialogRequested?.Invoke(this, EventArgs.Empty);

		Sidebar.SettingsRequested += (_, _) =>
			SettingsRequested?.Invoke(this, EventArgs.Empty);

		PromptInput.SendRequested += OnSendRequested;
		PromptInput.CancelRequested += OnCancelRequested;

		ChatFeed.OpenCodePanelRequested += OnOpenCodePanelRequested;
	}

	private void SelectFirstChatIfAny()
	{
		var first = Sidebar.Chats.FirstOrDefault();

		if (first is not null)
		{
			Sidebar.SelectedChat = first;
		}
	}

	private void OnChatSelected(object? sender, Chat? chat)
	{
		_currentChat = chat;
		HasActiveChat = chat is not null;

		if (chat is null)
		{
			ChatFeed.Clear();
			CodePanel.Hide();
			return;
		}

		ChatFeed.LoadChat(chat);
		CodePanel.Hide();
		ErrorMessage = null;

		var settings = _settingsService.Load();

		PromptInput.SetCurrentModel(
			chat.ModelId,
			chat.Provider,
			settings.ApiSource);
	}

	public void CreateChatWithModel(ProviderType provider, string modelId)
	{
		var chat = new Chat
		{
			Provider = provider,
			ModelId = modelId
		};

		if (!_chatHistoryService.TrySaveChat(chat, out var error))
		{
			ErrorMessage = error;
			return;
		}

		Sidebar.AddChat(chat);
	}

	private bool IsCurrentChat(Chat chat)
	{
		return _currentChat?.Id == chat.Id;
	}

	private bool IsChatAvailable(Chat chat)
	{
		return Sidebar.Chats.Any(item => item.Id == chat.Id);
	}

	#endregion

	#region Code panel and attachments

	private void OnOpenCodePanelRequested(object? sender, Message message)
	{
		var (code, language) = ExtractCodeBlock(message.Text);

		if (string.IsNullOrWhiteSpace(code))
		{
			return;
		}

		if (code.Split('\n').Length < MinimumCodeBlockLines)
		{
			return;
		}

		CodePanel.Show(code, language, "Фрагмент кода");
	}

	private static (string Code, string Language) ExtractCodeBlock(string text)
	{
		var match = CodeBlockRegex.Match(text);

		if (!match.Success)
		{
			return (text, "text");
		}

		var language = match.Groups[1].Value;

		if (string.IsNullOrWhiteSpace(language))
		{
			language = "text";
		}

		return (match.Groups[2].Value, language);
	}

	[RelayCommand]
	private void OpenAttachment(Attachment? attachment)
	{
		if (attachment is null)
		{
			return;
		}

		CodePanel.Show(
			attachment.Content,
			"text",
			attachment.FileName);
	}

	[RelayCommand]
	private void SaveAttachment(Attachment? attachment)
	{
		if (attachment is null)
		{
			return;
		}

		var path = _fileDialog.SaveFile(
			"Все файлы (*.*)|*.*",
			"Сохранить файл",
			attachment.FileName);

		if (path is null)
		{
			return;
		}

		try
		{
			File.WriteAllText(path, attachment.Content);
		}
		catch (Exception ex)
		{
			ErrorMessage = $"Ошибка сохранения: {ex.Message}";
		}
	}

	#endregion

	#region Message editing

	[RelayCommand]
	private void StartEdit(Message? message)
	{
		if (IsGenerating
			|| message is null
			|| message.Role != MessageRole.User)
		{
			return;
		}

		if (_currentChat is null
			|| message.ChatId != _currentChat.Id)
		{
			return;
		}

		message.EditDraft = message.Text;
		message.IsEditing = true;
	}

	[RelayCommand]
	private void CancelEdit(Message? message)
	{
		if (message is null)
		{
			return;
		}

		message.EditDraft = message.Text;
		message.IsEditing = false;
	}

	[RelayCommand]
	private async Task SubmitEditAsync(Message? message)
	{
		if (IsGenerating
			|| message is null
			|| _currentChat is not { } chat)
		{
			return;
		}

		if (message.ChatId != chat.Id)
		{
			return;
		}

		if (!IsChatAvailable(chat))
		{
			ErrorMessage = "Чат больше не существует.";
			return;
		}

		var editedText = message.EditDraft;

		if (string.IsNullOrWhiteSpace(editedText))
		{
			ErrorMessage = "Сообщение не может быть пустым.";
			return;
		}

		if (string.Equals(
			editedText,
			message.Text,
			StringComparison.Ordinal))
		{
			message.EditDraft = message.Text;
			message.IsEditing = false;
			return;
		}

		var editedMessage = new Message
		{
			Id = message.Id,
			ChatId = chat.Id,
			Role = MessageRole.User,
			Text = editedText,
			CreatedAt = message.CreatedAt,
			Attachments = message.Attachments
				.Select(attachment => new Attachment
				{
					FileName = attachment.FileName,
					Content = attachment.Content,
					SizeBytes = attachment.SizeBytes
				})
				.ToList()
		};

		if (!_chatHistoryService.TryReplaceFromMessage(
			chat,
			message.Id,
			editedMessage,
			out var error))
		{
			ErrorMessage = error;

			if (IsCurrentChat(chat))
			{
				ChatFeed.LoadChat(chat);
			}

			return;
		}

		message.EditDraft = message.Text;
		message.IsEditing = false;

		if (IsCurrentChat(chat))
		{
			ChatFeed.LoadChat(chat);
		}

		ErrorMessage = null;

		var enableWebSearch = PromptInput.IsWebSearchEnabled;

		await GenerateAssistantResponseAsync(
			chat,
			enableWebSearch);
	}

	#endregion

	#region Sending messages

	private async void OnSendRequested(object? sender, EventArgs e)
	{
		if (IsGenerating
			|| _currentChat is not { } chat)
		{
			return;
		}

		var promptText = PromptInput.PromptText;
		var attachments = PromptInput.GetAttachments();

		if (string.IsNullOrWhiteSpace(promptText)
			&& attachments.Count == 0)
		{
			return;
		}

		var enableWebSearch = PromptInput.IsWebSearchEnabled;

		var userMessage = BuildUserMessage(
			chat,
			promptText,
			attachments);

		if (!TryAppendUserMessage(chat, userMessage))
		{
			return;
		}

		PromptInput.ClearInput();
		ErrorMessage = null;

		await GenerateAssistantResponseAsync(
			chat,
			enableWebSearch);
	}

	private static Message BuildUserMessage(
		Chat chat,
		string promptText,
		IReadOnlyList<Attachment> attachments)
	{
		return new Message
		{
			ChatId = chat.Id,
			Role = MessageRole.User,
			Text = promptText,
			Attachments = attachments.ToList()
		};
	}

	private bool TryAppendUserMessage(
		Chat chat,
		Message message)
	{
		if (!_chatHistoryService.TryAppendMessage(
			chat,
			message,
			out var error))
		{
			ErrorMessage = error;
			return false;
		}

		if (IsCurrentChat(chat))
		{
			ChatFeed.Messages.Add(message);
		}

		return true;
	}

	#endregion

	#region Assistant generation

	private async Task GenerateAssistantResponseAsync(
		Chat chat,
		bool enableWebSearch)
	{
		if (IsGenerating)
		{
			return;
		}

		if (!IsChatAvailable(chat))
		{
			return;
		}

		IsGenerating = true;
		PromptInput.SetGenerating(true);

		var cancellation = new CancellationTokenSource();

		_generationCts = cancellation;

		Message? assistantMessage = null;
		var assistantWasAdded = false;

		try
		{
			// Захватываем историю до создания пустого сообщения ассистента.
			var conversationHistory = chat.Messages.ToList();

			assistantMessage = new Message
			{
				ChatId = chat.Id,
				Role = MessageRole.Assistant
			};

			chat.Messages.Add(assistantMessage);
			assistantWasAdded = true;

			if (IsCurrentChat(chat))
			{
				ChatFeed.Messages.Add(assistantMessage);
			}

			await _chatGenerationService.GenerateAsync(
				chat,
				conversationHistory,
				assistantMessage,
				enableWebSearch,
				cancellation.Token);

			CommitAssistantMessage(
				chat,
				assistantMessage,
				reportEmptyResponse: true);
		}
		catch (OperationCanceledException)
		{
			if (assistantWasAdded && assistantMessage is not null)
			{
				CommitAssistantMessage(
					chat,
					assistantMessage,
					reportEmptyResponse: false);
			}
		}
		catch (Exception ex)
		{
			SetChatError(chat, ex.Message);

			if (assistantWasAdded && assistantMessage is not null)
			{
				CommitAssistantMessage(
					chat,
					assistantMessage,
					reportEmptyResponse: false);
			}
		}
		finally
		{
			if (ReferenceEquals(_generationCts, cancellation))
			{
				_generationCts = null;
			}

			cancellation.Dispose();

			IsGenerating = false;
			PromptInput.SetGenerating(false);
		}
	}

	private void CommitAssistantMessage(
		Chat chat,
		Message assistantMessage,
		bool reportEmptyResponse)
	{
		if (string.IsNullOrWhiteSpace(assistantMessage.Text))
		{
			chat.Messages.Remove(assistantMessage);

			if (IsCurrentChat(chat))
			{
				ChatFeed.Messages.Remove(assistantMessage);
			}

			if (reportEmptyResponse)
			{
				SetChatError(
					chat,
					"Модель вернула пустой ответ.");
			}

			return;
		}

		// Удалённый во время генерации чат нельзя восстанавливать через Upsert.
		if (!IsChatAvailable(chat))
		{
			chat.Messages.Remove(assistantMessage);
			return;
		}

		if (!_chatHistoryService.TrySaveChat(chat, out var error))
		{
			SetChatError(chat, error ?? "Не удалось сохранить ответ.");
		}
	}

	private void SetChatError(Chat chat, string message)
	{
		ErrorMessage = IsCurrentChat(chat)
			? message
			: $"Чат «{chat.Title}»: {message}";
	}

	private void OnCancelRequested(object? sender, EventArgs e)
	{
		_generationCts?.Cancel();
	}

	#endregion
}