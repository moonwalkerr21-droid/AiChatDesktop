using System.Collections.ObjectModel;
using System.Windows;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels
{
	/// <summary>
	/// ViewModel ленты сообщений.
	/// </summary>
	public partial class ChatFeedViewModel : ObservableObject
	{
		#region Data
		#region Fields
		private readonly IChatStorageService _storage;

		private ObservableCollection<Message> _messages = new();
		#endregion
		#endregion

		#region Properties
		/// <summary>
		/// Идентификатор текущего чата.
		/// </summary>
		public Guid ChatId
		{
			get;
			private set;
		}

		/// <summary>
		/// Коллекция сообщений текущего чата.
		/// </summary>
		public ObservableCollection<Message> Messages
		{
			get => _messages;
			private set => SetProperty(ref _messages, value);
		}

		/// <summary>
		/// Событие открытия блока кода в правой панели.
		/// </summary>
		public event EventHandler<Message>? OpenCodePanelRequested;
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует новый экземпляр типа <see cref="ChatFeedViewModel" />.
		/// </summary>
		/// <param name="storage">Хранилище истории чатов.</param>
		public ChatFeedViewModel(
			IChatStorageService storage
		)
		{
			_storage = storage
				?? throw new ArgumentNullException(nameof(storage));
		}
		#endregion

		#region Public
		/// <summary>
		/// Загружает сообщения выбранного чата.
		/// </summary>
		/// <param name="chat">Чат для выполнения операции.</param>
		public void LoadChat(Chat chat)
		{
			ChatId = chat.Id;

			Messages = new ObservableCollection<Message>(
				chat.Messages);
		}

		/// <summary>
		/// Очищает ленту сообщений.
		/// </summary>
		public void Clear()
		{
			ChatId = Guid.Empty;

			Messages = new ObservableCollection<Message>();
		}

		/// <summary>
		/// Создаёт операцию чтения изображения.
		/// </summary>
		/// <param name="imageId">Идентификатор изображения.</param>
		public Func<byte[]> GetReader(Guid imageId)
		{
			var chatId = ChatId;

			return () => _storage.ReadImage(
				chatId,
				imageId);
		}
		#endregion

		#region Private
		[RelayCommand]
		private void OpenCode(Message? message)
		{
			if (message?.CanOpenCode == true
				&& message.ChatId == ChatId)
			{
				OpenCodePanelRequested?.Invoke(
					this,
					message);
			}
		}

		[RelayCommand]
		private void CopyMessage(Message? message)
		{
			CopyCode(message?.Text);
		}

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
			catch (System.Runtime.InteropServices.ExternalException)
			{
				MessageBox.Show(
					"Буфер обмена занят. Повторите копирование.",
					"AiChatDesktop");
			}
		}
		#endregion
	}
}
