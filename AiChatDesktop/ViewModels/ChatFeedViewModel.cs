using AiChatDesktop.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel ленты сообщений.
/// </summary>
public partial class ChatFeedViewModel : ObservableObject
{
    public ObservableCollection<Message> Messages
    {
        get;
    } = new();

    public event EventHandler<Message>? OpenCodePanelRequested;

    public void LoadChat(Chat chat)
    {
        Messages.Clear();
        foreach (var message in chat.Messages)
        {
            Messages.Add(message);
        }
    }

    public void Clear()
    {
        Messages.Clear();
    }

    [RelayCommand]
    private void OpenCodePanel(Message? message)
    {
        if (message is null || string.IsNullOrWhiteSpace(message.Text))
        {
            return;
        }
        OpenCodePanelRequested?.Invoke(this, message);
    }

    /// <summary>
    /// Копирует переданный текст (код) в буфер обмена.
    /// </summary>
    [RelayCommand]
    private void CopyCode(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        try
        {
            Clipboard.SetText(text);
        }
        catch {}
    }
}
