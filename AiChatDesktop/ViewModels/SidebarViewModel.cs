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
	#region Data
	private readonly IChatStorageService _storage;
	private readonly ChatWorkspace _workspace;
	private readonly HashSet<Guid> _loaded = new();
	private int _selectionVersion;

	[ObservableProperty]
	private Chat? _selectedChat;
	#endregion

	#region Properties

	public ObservableCollection<Chat> Chats
	{
		get;
	} = new();
	#endregion

	#region Events
	public event EventHandler<Chat?>? ChatSelected;
	public event EventHandler? NewChatRequested;
	public event EventHandler? SettingsRequested;
	#endregion

	#region .ctor
	/// <summary>
	/// Создаёт панель со списком заголовков чатов.
	/// </summary>
	public SidebarViewModel(IChatStorageService storage, ChatWorkspace workspace)
	{
		_storage = storage;
		_workspace = workspace;
	}
	#endregion

	#region Public
	/// <summary>
	/// Загружает только заголовки. Содержимое открывается по требованию.
	/// </summary>
	public async Task InitializeAsync()
	{
		var headers = await Task.Run(_storage.GetAllChats);

		foreach (var chat in headers)
		{
			Chats.Add(chat);
		}
	}

	/// <summary>
	/// Выбирает только что сохранённый чат.
	/// </summary>
	public void AddChat(Chat chat)
	{
		_loaded.Add(chat.Id);
		Chats.Insert(0, chat);
		SelectedChat = chat;
	}
	#endregion

	#region Private
	partial void OnSelectedChatChanged(Chat? value)
	{
		_ = SelectAsync(value);
	}

	private async Task SelectAsync(Chat? value)
	{
		var version = ++_selectionVersion;

		if (value != null && !_loaded.Contains(value.Id))
		{
			ChatSelected?.Invoke(this, null);
			try
			{
				var saved = await Task.Run(() => _storage.GetChat(value.Id));

				if (version != _selectionVersion || !Chats.Contains(value))
				{
					return;
				}

				if (saved == null)
				{
					throw new InvalidOperationException("Чат не найден.");
				}

				value.Messages = saved.Messages;
				_loaded.Add(value.Id);
			}
			catch (Exception ex)
			{
				if (version == _selectionVersion)
				{
					SelectedChat = null;
					MessageBox.Show(ex.Message, "История");
				}

				return;
			}
		}

		ChatSelected?.Invoke(this, value);
	}
	#endregion

	#region Commands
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
	private async Task DeleteChatAsync(Chat? chat)
	{
		if (chat == null)
		{
			return;
		}

		if (_workspace.GeneratingChat == chat)
		{
			MessageBox.Show("Сначала остановите генерацию ответа.");
			return;
		}

		var error = await _workspace.WriteAsync(() =>
		{
			_storage.DeleteChat(chat.Id);
			return null;
		});

		if (error != null)
		{
			MessageBox.Show(error);
			return;
		}

		_loaded.Remove(chat.Id);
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
	private async Task SaveRenameAsync(Chat? chat)
	{
		if (chat == null || !chat.IsEditingTitle)
		{
			return;
		}

		chat.IsEditingTitle = false;
		if (string.IsNullOrWhiteSpace(chat.Title))
		{
			chat.Title = "Новый чат";
		}

		var error = await _workspace.WriteAsync(() =>
		{
			_storage.SaveHeader(chat);
			return null;
		});

		if (error != null)
		{
			MessageBox.Show(error);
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
	#endregion
}
