using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel ленты сообщений.
/// </summary>
public partial class ChatFeedViewModel(
	IChatStorageService storage) : ObservableObject
{
	#region Data
	private ObservableCollection<Message> _messages = new();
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
	#endregion

	#region Events
	/// <summary>
	/// Событие открытия блока кода в правой панели.
	/// </summary>
	public event EventHandler<Message>? OpenCodePanelRequested;
	#endregion

	#region Public
	/// <summary>
	/// Загружает сообщения выбранного чата.
	/// </summary>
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
	public Func<byte[]> GetReader(Guid imageId)
	{
		var chatId = ChatId;

		return () => storage.ReadImage(
			chatId,
			imageId);
	}
	#endregion

	#region Commands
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