using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Text.RegularExpressions;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// Корневая ViewModel.
/// </summary>
public partial class MainViewModel : ObservableObject
{
	private const int MinimumCodeBlockLines = 20;
	private static readonly Regex CodeBlockRegex = new(
		@"```(\w+)?\s*\n(.*?)```",
		RegexOptions.Singleline | RegexOptions.Compiled);

	private readonly ChatServiceFactory _chatServiceFactory;
	private readonly IChatStorageService _storage;
	private readonly ISettingsService _settingsService;
	private readonly IFileDialogService _fileDialog;

	private CancellationTokenSource? _generationCts;
	private Chat? _currentChat;

	[ObservableProperty] private bool _isGenerating;
	[ObservableProperty] private string? _errorMessage;
	[ObservableProperty] private bool _hasActiveChat;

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
		_chatServiceFactory = chatServiceFactory;
		_storage = storage;
		_settingsService = settingsService;
		_fileDialog = fileDialog;
		Sidebar = sidebar;
		ChatFeed = chatFeed;
		PromptInput = promptInput;
		CodePanel = codePanel;

		WireEvents();
		SelectFirstChatIfAny();
	}

	private void WireEvents()
	{
		Sidebar.ChatSelected += OnChatSelected;
		Sidebar.NewChatRequested += (_, _) => NewChatDialogRequested?.Invoke(this, EventArgs.Empty);
		Sidebar.SettingsRequested += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
		PromptInput.SendRequested += OnSendRequested;
		PromptInput.CancelRequested += OnCancelRequested;
		ChatFeed.OpenCodePanelRequested += OnOpenCodePanelRequested;
	}

	public void CreateChatWithModel(ProviderType provider, string modelId)
	{
		var chat = new Chat
		{
			Provider = provider,
			ModelId = modelId
		};

		try
		{
			_storage.SaveChat(chat);
		}
		catch (StorageException ex)
		{
			ErrorMessage = ex.Message;
			return;
		}

		Sidebar.AddChat(chat);
	}

	private void SelectFirstChatIfAny()
	{
		var first = Sidebar.Chats.FirstOrDefault();
		if (first != null)
		{
			Sidebar.SelectedChat = first;
		}
	}

	private void OnChatSelected(object? sender, Chat? chat)
	{
		_currentChat = chat;
		HasActiveChat = chat != null;

		if (chat == null)
		{
			ChatFeed.Clear();
			CodePanel.Hide();
			return;
		}

		ChatFeed.LoadChat(chat);
		CodePanel.Hide();
		ErrorMessage = null;
		PromptInput.SetCurrentModel(chat.ModelId);
	}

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
		if (attachment == null)
		{
			return;
		}

		CodePanel.Show(attachment.Content, "text", attachment.FileName);
	}

	[RelayCommand]
	private void SaveAttachment(Attachment? attachment)
	{
		if (attachment == null)
		{
			return;
		}

		var path = _fileDialog.SaveFile("Все файлы (*.*)|*.*", "Сохранить файл", attachment.FileName);
		if (path == null)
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

	[RelayCommand]
	private void StartEdit(Message? message)
	{
		if (IsGenerating || message == null || message.Role != MessageRole.User)
		{
			return;
		}

		if (_currentChat == null || message.ChatId != _currentChat.Id)
		{
			return;
		}

		message.EditDraft = message.Text;
		message.IsEditing = true;
	}

	[RelayCommand]
	private void CancelEdit(Message? message)
	{
		if (message == null)
		{
			return;
		}

		message.EditDraft = message.Text;
		message.IsEditing = false;
	}

	[RelayCommand]
	private async Task SubmitEditAsync(Message? message)
	{
		if (IsGenerating || message == null || _currentChat is not { } chat)
		{
			return;
		}

		if (message.ChatId != chat.Id)
		{
			return;
		}

		var messageIndex = chat.Messages.FindIndex(item => item.Id == message.Id);
		if (messageIndex < 0)
		{
			message.IsEditing = false;
			return;
		}

		var editedText = message.EditDraft;
		if (string.IsNullOrWhiteSpace(editedText))
		{
			ErrorMessage = "Сообщение не может быть пустым.";
			return;
		}

		if (string.Equals(editedText, message.Text, StringComparison.Ordinal))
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

		var previousMessages = chat.Messages.ToList();
		chat.Messages.RemoveRange(messageIndex, chat.Messages.Count - messageIndex);
		chat.Messages.Add(editedMessage);

		try
		{
			_storage.SaveChat(chat);
		}
		catch (StorageException ex)
		{
			chat.Messages.Clear();
			chat.Messages.AddRange(previousMessages);
			if (IsCurrentChat(chat))
			{
				ChatFeed.LoadChat(chat);
			}

			ErrorMessage = ex.Message;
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
		await GenerateAssistantResponseAsync(chat, enableWebSearch);
	}

	private async void OnSendRequested(object? sender, EventArgs e)
	{
		if (IsGenerating || _currentChat is not { } chat)
		{
			return;
		}

		var promptText = PromptInput.PromptText;
		if (string.IsNullOrWhiteSpace(promptText))
		{
			return;
		}

		var enableWebSearch = PromptInput.IsWebSearchEnabled;
		var userMessage = BuildUserMessage(chat, promptText, PromptInput.GetAttachments());

		if (!TryAppendUserMessage(chat, userMessage))
		{
			return;
		}

		PromptInput.ClearInput();
		ErrorMessage = null;
		await GenerateAssistantResponseAsync(chat, enableWebSearch);
	}

	private Message BuildUserMessage(
		Chat chat,
		string promptText,
		IReadOnlyList<Attachment> attachments)
	{
		var message = new Message
		{
			ChatId = chat.Id,
			Role = MessageRole.User,
			Text = promptText
		};

		foreach (var attachment in attachments)
		{
			message.Attachments.Add(attachment);
		}

		return message;
	}

	private bool TryAppendUserMessage(Chat chat, Message message)
	{
		chat.Messages.Add(message);

		try
		{
			_storage.SaveChat(chat);
		}
		catch (StorageException ex)
		{
			chat.Messages.Remove(message);
			ErrorMessage = ex.Message;
			return false;
		}

		if (IsCurrentChat(chat))
		{
			ChatFeed.Messages.Add(message);
		}

		return true;
	}

	private async Task GenerateAssistantResponseAsync(Chat chat, bool enableWebSearch)
	{
		if (IsGenerating)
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

			await StreamAssistantResponseAsync(
				chat,
				conversationHistory,
				assistantMessage,
				cancellation.Token,
				enableWebSearch);

			CommitAssistantMessage(chat, assistantMessage, reportEmptyResponse: true);
		}
		catch (OperationCanceledException)
		{
			if (assistantWasAdded && assistantMessage != null)
			{
				CommitAssistantMessage(chat, assistantMessage, reportEmptyResponse: false);
			}
		}
		catch (Exception ex)
		{
			SetChatError(chat, ex.Message);
			if (assistantWasAdded && assistantMessage != null)
			{
				CommitAssistantMessage(chat, assistantMessage, reportEmptyResponse: false);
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

	private async Task StreamAssistantResponseAsync(
		Chat chat,
		IReadOnlyList<Message> conversationHistory,
		Message assistantMessage,
		CancellationToken token,
		bool enableWebSearch)
	{
		var settings = _settingsService.Load();
		var chatService = _chatServiceFactory.GetService(
			chat.Provider,
			settings.ApiSource,
			chat.ModelId,
			enableWebSearch);

		var stream = chatService.StreamMessageAsync(
			conversationHistory,
			chat.ModelId,
			settings.SystemPrompt,
			enableWebSearch,
			token);

		await foreach (var chunk in stream.WithCancellation(token))
		{
			if (chunk.Type == StreamChunkType.Reasoning)
			{
				assistantMessage.ReasoningText += chunk.Text;
			}
			else
			{
				assistantMessage.Text += chunk.Text;
			}
		}
	}

	private void CommitAssistantMessage(Chat chat, Message assistantMessage, bool reportEmptyResponse)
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
				SetChatError(chat, "Модель вернула пустой ответ.");
			}

			return;
		}

		if (!Sidebar.Chats.Any(item => item.Id == chat.Id))
		{
			chat.Messages.Remove(assistantMessage);
			return;
		}

		try
		{
			_storage.SaveChat(chat);
		}
		catch (StorageException ex)
		{
			SetChatError(chat, ex.Message);
		}
	}

	private void SetChatError(Chat chat, string message)
	{
		ErrorMessage = IsCurrentChat(chat)
			? message
			: $"Чат «{chat.Title}»: {message}";
	}

	private bool IsCurrentChat(Chat chat) => _currentChat?.Id == chat.Id;

	private void OnCancelRequested(object? sender, EventArgs e) => _generationCts?.Cancel();
}
