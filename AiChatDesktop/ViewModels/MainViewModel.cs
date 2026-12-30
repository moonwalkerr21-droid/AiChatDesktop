using System.IO;
using System.Text.RegularExpressions;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels
{
	/// <summary>
	/// Корневая ViewModel главного окна.
	/// </summary>
	public partial class MainViewModel : ObservableObject
	{
		#region Data
		#region Consts
		private const int MinimumCodeBlockLines = 20;
		#endregion

		#region Fields
		private static readonly Regex _codeBlockRegex = new(
			@"```(\w+)?\s*\n(.*?)```",
			RegexOptions.Singleline | RegexOptions.Compiled);

		private readonly IChatHistoryService _chatHistoryService;

		private readonly AssistantStream _stream;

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
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Состояние фоновых операций с историей.
		/// </summary>
		public ChatWorkspace Workspace
		{
			get;
		}

		/// <summary>
		/// ViewModel боковой панели.
		/// </summary>
		public SidebarViewModel Sidebar
		{
			get;
		}

		/// <summary>
		/// ViewModel ленты сообщений.
		/// </summary>
		public ChatFeedViewModel ChatFeed
		{
			get;
		}

		/// <summary>
		/// ViewModel поля ввода.
		/// </summary>
		public PromptInputViewModel PromptInput
		{
			get;
		}

		/// <summary>
		/// ViewModel панели кода.
		/// </summary>
		public CodePanelViewModel CodePanel
		{
			get;
		}

		/// <summary>
		/// Возникает при запросе открытия настроек.
		/// </summary>
		public event EventHandler? SettingsRequested;

		/// <summary>
		/// Возникает при запросе создания нового чата.
		/// </summary>
		public event EventHandler? NewChatDialogRequested;
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует корневую ViewModel главного окна.
		/// </summary>
		/// <param name="chatHistoryService">Сервис управления историей чатов.</param>
		/// <param name="stream">Поток ответов модели.</param>
		/// <param name="workspace">Состояние рабочей области чата.</param>
		/// <param name="settingsService">Сервис настроек.</param>
		/// <param name="fileDialog">Сервис выбора файлов.</param>
		/// <param name="sidebar">Модель боковой панели.</param>
		/// <param name="chatFeed">Модель ленты сообщений.</param>
		/// <param name="promptInput">Модель редактора запроса.</param>
		/// <param name="codePanel">Модель панели кода.</param>
		public MainViewModel(
			IChatHistoryService chatHistoryService,
			AssistantStream stream,
			ChatWorkspace workspace,
			ISettingsService settingsService,
			IFileDialogService fileDialog,
			SidebarViewModel sidebar,
			ChatFeedViewModel chatFeed,
			PromptInputViewModel promptInput,
			CodePanelViewModel codePanel
		)
		{
			_chatHistoryService = chatHistoryService
				?? throw new ArgumentNullException(nameof(chatHistoryService));

			_stream = stream;
			Workspace = workspace;

			_settingsService = settingsService
				?? throw new ArgumentNullException(nameof(settingsService));

			_fileDialog = fileDialog
				?? throw new ArgumentNullException(nameof(fileDialog));

			Sidebar = sidebar
				?? throw new ArgumentNullException(nameof(sidebar));

			ChatFeed = chatFeed
				?? throw new ArgumentNullException(nameof(chatFeed));

			PromptInput = promptInput
				?? throw new ArgumentNullException(nameof(promptInput));

			CodePanel = codePanel
				?? throw new ArgumentNullException(nameof(codePanel));

			WireEvents();
			SelectFirstChatIfAny();
		}
		#endregion

		#region Public
		/// <summary>
		/// Обновляет доступные возможности после изменения профилей.
		/// </summary>
		public void RefreshProfile()
		{
			if (_currentChat is not { } chat)
			{
				return;
			}

			AppSettings settings;

			try
			{
				settings = _settingsService.LoadProfile(chat.ProfileId);
			}
			catch (InvalidOperationException ex)
			{
				ErrorMessage = ex.Message;
				PromptInput.SetCurrentModel(null);
				return;
			}

			PromptInput.ProfileName = settings.ProfileName;

			PromptInput.SetCurrentModel(
				chat.ModelId,
				chat.Provider,
				settings.ApiSource);
		}

		/// <summary>
		/// Создаёт чат с указанной моделью.
		/// </summary>
		/// <param name="provider">Формат API провайдера.</param>
		/// <param name="modelId">Идентификатор модели.</param>
		/// <param name="profileId">Идентификатор профиля подключения.</param>
		public async Task CreateChatWithModelAsync(
			ProviderType provider,
			string modelId,
			Guid profileId
		)
		{
			var chat = new Chat
			{
				ProfileId = profileId,
				Provider = provider,
				ModelId = modelId
			};

			var error = await Workspace.WriteAsync(() =>
				{
					_chatHistoryService.TrySaveChat(chat, out var failure);
					return failure;
				});

			if (error != null)
			{
				ErrorMessage = error;
				return;
			}

			Sidebar.AddChat(chat);
		}
		#endregion

		#region Private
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

		private void OnChatSelected(
			object? sender,
			Chat? chat
		)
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

			RefreshProfile();
		}

		private bool IsCurrentChat(Chat chat)
		{
			return _currentChat?.Id == chat.Id;
		}

		private bool IsChatAvailable(Chat chat)
		{
			return Sidebar.Chats.Any(item => item.Id == chat.Id);
		}

		private void OnOpenCodePanelRequested(
			object? sender,
			Message message
		)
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
			var match = _codeBlockRegex.Match(text);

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
				Attachments = [.. message.Attachments]
			};

			var error = await Workspace.WriteAsync(() =>
				{
					_chatHistoryService.TryReplaceFromMessage(chat, message.Id, editedMessage, out var failure);
					return failure;
				});

			if (error != null)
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

		private async void OnSendRequested(
			object? sender,
			EventArgs e
		)
		{
			try
			{
				await SendMessageAsync();
			}
			catch (Exception ex)
			{
				ErrorMessage = ex.Message;
			}
		}

		private async Task SendMessageAsync()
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

			if (!await AppendUserMessageAsync(chat, userMessage))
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
			IReadOnlyList<Attachment> attachments
		)
		{
			return new Message
			{
				ChatId = chat.Id,
				Role = MessageRole.User,
				Text = promptText,
				Attachments = attachments.ToList()
			};
		}

		private async Task<bool> AppendUserMessageAsync(
			Chat chat,
			Message message
		)
		{
			var error = await Workspace.WriteAsync(() =>
				{
					_chatHistoryService.TryAppendMessage(chat, message, out var failure);
					return failure;
				});

			if (error != null)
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

		private async Task GenerateAssistantResponseAsync(
			Chat chat,
			bool enableWebSearch
		)
		{
			if (IsGenerating)
			{
				return;
			}

			if (!IsChatAvailable(chat))
			{
				return;
			}

			Workspace.GeneratingChat = chat;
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

				await _stream.RunAsync(
					chat,
					conversationHistory,
					assistantMessage,
					enableWebSearch,
					cancellation.Token);

				await CommitAssistantMessageAsync(
					chat,
					assistantMessage,
					reportEmptyResponse: true);
			}
			catch (OperationCanceledException)
			{
				if (assistantWasAdded && assistantMessage is not null)
				{
					await CommitAssistantMessageAsync(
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
					await CommitAssistantMessageAsync(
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

				Workspace.GeneratingChat = null;
				IsGenerating = false;
				PromptInput.SetGenerating(false);
			}
		}

		private async Task CommitAssistantMessageAsync(
			Chat chat,
			Message assistantMessage,
			bool reportEmptyResponse
		)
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

			if (!IsChatAvailable(chat))
			{
				chat.Messages.Remove(assistantMessage);
				return;
			}

			var error = await Workspace.WriteAsync(() =>
				{
					_chatHistoryService.TrySaveChat(chat, out var failure, chat.Messages.Count - 1);
					return failure;
				});

			if (error != null)
			{
				SetChatError(
					chat,
					error ?? "Не удалось сохранить ответ.");
			}
		}

		private void SetChatError(
			Chat chat,
			string message
		)
		{
			ErrorMessage = IsCurrentChat(chat)
				? message
				: $"Чат «{chat.Title}»: {message}";
		}

		private void OnCancelRequested(
			object? sender,
			EventArgs e
		)
		{
			_generationCts?.Cancel();
		}
		#endregion
	}
}
