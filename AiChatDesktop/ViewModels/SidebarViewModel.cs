using AiChatDesktop.Models;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel сайдбара.
/// </summary>
public partial class SidebarViewModel : ObservableObject
{
    private readonly IChatStorageService _storage;

    public ObservableCollection<Chat> Chats
    {
        get;
    } = new();

    [ObservableProperty]
    private Chat? _selectedChat;

    public event EventHandler<Chat?>? ChatSelected;
    public event EventHandler? NewChatRequested;
    public event EventHandler? SettingsRequested;

    public SidebarViewModel(IChatStorageService storage)
    {
        _storage = storage;
        LoadChats();
    }

    private void LoadChats()
    {
        try
        {
            foreach (var chat in _storage.GetAllChats())
            {
                Chats.Add(chat);
            }
        }
        catch (StorageException)
        {
        }
    }

    public void AddChat(Chat chat)
    {
        Chats.Insert(0, chat);
        SelectedChat = chat;
    }

    partial void OnSelectedChatChanged(Chat? value)
    {
        ChatSelected?.Invoke(this, value);
    }

    [RelayCommand]
    private void CreateNewChat()
    {
        NewChatRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void OpenSettings()
    {
        SettingsRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void DeleteChat(Chat? chat)
    {
        if (chat == null)
        {
            return;
        }

        try
        {
            _storage.DeleteChat(chat.Id);
        }
        catch (StorageException ex)
        {
            MessageBox.Show(ex.Message);
            return;
        }

        Chats.Remove(chat);
        if (SelectedChat == chat)
        {
            SelectedChat = Chats.FirstOrDefault();
        }
    }

    [RelayCommand]
    private void StartRename(Chat? chat)
    {
        if (chat != null)
        {
            chat.IsEditingTitle = true;
        }
    }

    [RelayCommand]
    private void SaveRename(Chat? chat)
    {
        if (chat == null)
        {
            return;
        }

        chat.IsEditingTitle = false;
        if (string.IsNullOrWhiteSpace(chat.Title))
        {
            chat.Title = "Новый чат";
        }

        try
        {
            _storage.SaveChat(chat);
        }
        catch (StorageException ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    [RelayCommand]
    private void CancelRename(Chat? chat)
    {
        if (chat != null)
        {
            chat.IsEditingTitle = false;
        }
    }
}
