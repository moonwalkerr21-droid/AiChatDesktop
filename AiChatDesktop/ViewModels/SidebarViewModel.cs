using System.Collections.ObjectModel;
using System.Windows;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels
{
	/// <summary>
	/// ViewModel сайдбара.
	/// </summary>
	public partial class SidebarViewModel : ObservableObject
	{
		#region Data
		#region Fields
		private readonly IChatStorageService _storage;

		private readonly ChatWorkspace _workspace;

		private readonly HashSet<Guid> _loaded = new();

		private int _selectionVersion;

		[ObservableProperty]
		private Chat? _selectedChat;
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Возвращает список чатов боковой панели.
		/// </summary>
		public ObservableCollection<Chat> Chats
		{
			get;
		} = new();

		/// <summary>
		/// Возникает при выборе чата.
		/// </summary>
		public event EventHandler<Chat?>? ChatSelected;

		/// <summary>
		/// Возникает при запросе создания чата.
		/// </summary>
		public event EventHandler? NewChatRequested;

		/// <summary>
		/// Возникает при открытии настроек.
		/// </summary>
		public event EventHandler? SettingsRequested;
		#endregion

		#region .ctor
		/// <summary>
		/// Создаёт панель со списком заголовков чатов.
		/// </summary>
		/// <param name="storage">Хранилище чатов.</param>
		/// <param name="workspace">Состояние рабочей области чата.</param>
		public SidebarViewModel(
			IChatStorageService storage,
			ChatWorkspace workspace
		)
		{
			_storage = storage
				?? throw new ArgumentNullException(nameof(storage));
			_workspace = workspace
				?? throw new ArgumentNullException(nameof(workspace));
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
		/// <param name="chat">Чат для выполнения операции.</param>
		public void AddChat(Chat chat)
		{
			_loaded.Add(chat.Id);
			Chats.Insert(0, chat);
			SelectedChat = chat;
		}

		partial void OnSelectedChatChanged(Chat? value)
		{
			_ = SelectAsync(value);
		}
		#endregion

		#region Private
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
}
