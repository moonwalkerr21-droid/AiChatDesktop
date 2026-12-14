using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// Корневая ViewModel.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private const int MinimumCodeBlockLines = 20;
    private static readonly Regex CodeBlockRegex = new(@"```(\w+)?\s*\n(.*?)```", RegexOptions.Singleline | RegexOptions.Compiled);

    private readonly ChatServiceFactory _chatServiceFactory;
    private readonly IChatStorageService _storage;
    private readonly ISettingsService _settingsService;
    private readonly IFileDialogService _fileDialog;

    private CancellationTokenSource? _cts;
    private Chat? _currentChat;

    [ObservableProperty] private bool _isGenerating;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private bool _hasActiveChat;

    public SidebarViewModel Sidebar 
    { 
        get; 
    }
    public ChatFeedViewModel ChatFeed 
    { 
        get; 
    }
    public PromptInputViewModel PromptInput 
    { 
        get; 
    }
    public CodePanelViewModel CodePanel 
    { 
        get; 
    }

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
        if (message != null && message.Role == MessageRole.User)
        {
            message.IsEditing = true;
        }
    }

    [RelayCommand]
    private void CancelEdit(Message? message)
    {
        if (message != null)
        {
            message.IsEditing = false;
        }
    }

    [RelayCommand]
    private async Task SubmitEditAsync(Message? message)
    {
        if (message == null || _currentChat == null || string.IsNullOrWhiteSpace(message.Text))
        {
            return;
        }

        message.IsEditing = false;
        var index = _currentChat.Messages.IndexOf(message);
        if (index < 0)
        {
            return;
        }

        for (int i = _currentChat.Messages.Count - 1; i >= index; i--)
        {
            var msg = _currentChat.Messages[i];
            _currentChat.Messages.RemoveAt(i);
            ChatFeed.Messages.Remove(msg);
        }

        var newMessage = new Message
        {
            ChatId = _currentChat.Id,
            Role = MessageRole.User,
            Text = message.Text
        };
        foreach (var att in message.Attachments)
        {
            newMessage.Attachments.Add(att);
        }

        AppendUserMessage(newMessage);
        PromptInput.ClearInput();

        var assistantMessage = StartAssistantMessage();
        _cts = new CancellationTokenSource();
        try
        {
            IsGenerating = true;
            PromptInput.SetGenerating(true);
            await StreamAssistantResponseAsync(assistantMessage, _cts.Token);
            CommitAssistantMessage(assistantMessage);
        }
        catch (OperationCanceledException) 
        { 
            CommitAssistantMessage(assistantMessage); 
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            ChatFeed.Messages.Remove(assistantMessage);
        }
        finally
        {
            _cts.Dispose(); _cts = null;
            IsGenerating = false;
            PromptInput.SetGenerating(false);
        }
    }

    private async void OnSendRequested(object? sender, EventArgs e)
    {
        if (IsGenerating)
        {
            return;
        }

        if (_currentChat == null)
        {
            return;
        }

        ErrorMessage = null;
        IsGenerating = true;
        PromptInput.SetGenerating(true);

        var userMessage = BuildUserMessage();
        AppendUserMessage(userMessage);
        await Application.Current.Dispatcher.InvokeAsync(() => PromptInput.ClearInput());

        var assistantMessage = StartAssistantMessage();
        _cts = new CancellationTokenSource();
        try
        {
            await StreamAssistantResponseAsync(assistantMessage, _cts.Token);
            CommitAssistantMessage(assistantMessage);
        }
        catch (OperationCanceledException) 
        { 
            CommitAssistantMessage(assistantMessage); 
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            ChatFeed.Messages.Remove(assistantMessage);
        }
        finally
        {
            _cts.Dispose(); _cts = null;
            IsGenerating = false;
            PromptInput.SetGenerating(false);
        }
    }

    private Message BuildUserMessage()
    {
        var message = new Message 
        { 
            ChatId = _currentChat!.Id, 
            Role = MessageRole.User, 
            Text = PromptInput.PromptText 
        };
        foreach (var attachment in PromptInput.GetAttachments())
        {
            message.Attachments.Add(attachment);
        }
        return message;
    }

    private void AppendUserMessage(Message message)
    {
        ChatFeed.Messages.Add(message);
        _currentChat!.Messages.Add(message);
    }

    private Message StartAssistantMessage()
    {
        var message = new Message 
        { 
            ChatId = _currentChat!.Id, 
            Role = MessageRole.Assistant 
        };
        ChatFeed.Messages.Add(message);
        return message;
    }

    private async Task StreamAssistantResponseAsync(Message assistantMessage, CancellationToken token)
    {
        var settings = _settingsService.Load();
        var chatService = _chatServiceFactory.GetService(_currentChat!.Provider);
        var stream = chatService.StreamMessageAsync(_currentChat.Messages, _currentChat.ModelId, settings.SystemPrompt, token);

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

    private void CommitAssistantMessage(Message assistantMessage)
    {
        if (string.IsNullOrEmpty(assistantMessage.Text))
        {
            ErrorMessage = "Модель вернула пустой ответ.";
            ChatFeed.Messages.Remove(assistantMessage);
            return;
        }
        _currentChat!.Messages.Add(assistantMessage);
        try 
        { 
            _storage.SaveChat(_currentChat); 
        }
        catch (StorageException ex) 
        { 
            ErrorMessage = ex.Message; 
        }
    }

    private void OnCancelRequested(object? sender, EventArgs e) => _cts?.Cancel();
}