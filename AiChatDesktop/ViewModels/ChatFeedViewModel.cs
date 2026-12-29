using AiChatDesktop.Models;
using AiChatDesktop.Services.Interfaces;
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
	private Guid _chatId;
	#endregion

	#region Properties
	/// <summary>
	/// Коллекция сообщений текущего чата.
	/// </summary>
	public ObservableCollection<Message> Messages
	{
		get;
	} = new();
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
		_chatId = chat.Id;

		Messages.Clear();

		foreach (var message in chat.Messages)
		{
			Messages.Add(message);
		}
	}

	/// <summary>
	/// Очищает ленту сообщений.
	/// </summary>
	public void Clear()
	{
		_chatId = Guid.Empty;

		Messages.Clear();
	}

	/// <summary>
	/// Создаёт операцию чтения изображения для текущего чата.
	/// </summary>
	public Func<byte[]> GetReader(Guid imageId)
	{
		var chatId = _chatId;

		return () => storage.ReadImage(
			chatId,
			imageId);
	}
	#endregion

	#region Commands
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