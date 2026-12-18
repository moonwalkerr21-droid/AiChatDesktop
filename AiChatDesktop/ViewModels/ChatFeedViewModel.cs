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
	/// <summary>
	/// Коллекция сообщений текущего чата.
	/// </summary>
	public ObservableCollection<Message> Messages
	{
		get;
	} = new();

	/// <summary>
	/// Событие запроса открытия блока кода в правой панели.
	/// </summary>
	public event EventHandler<Message>? OpenCodePanelRequested;

	/// <summary>
	/// Загружает сообщения выбранного чата.
	/// </summary>
	public void LoadChat(Chat chat)
	{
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
		Messages.Clear();
	}

	/// <summary>
	/// Копирует переданный код в буфер обмена.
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
		catch
		{
		}
	}

	/// <summary>
	/// Копирует полный markdown-текст сообщения в буфер обмена.
	/// </summary>
	[RelayCommand]
	private void CopyMessage(Message? message)
	{
		if (message == null || string.IsNullOrEmpty(message.Text))
		{
			return;
		}

		try
		{
			Clipboard.SetText(message.Text);
		}
		catch
		{
		}
	}
}