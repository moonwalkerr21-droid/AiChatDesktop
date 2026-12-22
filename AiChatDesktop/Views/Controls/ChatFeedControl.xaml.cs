using AiChatDesktop.Models;
using AiChatDesktop.ViewModels;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AiChatDesktop.Views.Controls;

/// <summary>
/// Логика ленты сообщений: управление подписками и ненавязчивая автопрокрутка.
/// </summary>
public partial class ChatFeedControl : UserControl
{
	private readonly HashSet<Message> _subscribedMessages = new();
	private ChatFeedViewModel? _viewModel;
	private bool _isNearBottom = true;
	private bool _scrollToEndQueued;

	public ChatFeedControl()
	{
		InitializeComponent();

		DataContextChanged += OnDataContextChanged;
		Loaded += OnLoaded;
		Unloaded += OnUnloaded;
		MessageScroll.ScrollChanged += OnMessageScrollChanged;
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		AttachToViewModel();
		_isNearBottom = true;
		QueueScrollToEnd(force: true);
	}

	private void OnUnloaded(object sender, RoutedEventArgs e)
	{
		DetachFromViewModel();
	}

	private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		AttachToViewModel();
	}

	private void AttachToViewModel()
	{
		DetachFromViewModel();

		_viewModel = DataContext as ChatFeedViewModel;
		if (_viewModel is null)
		{
			return;
		}

		_viewModel.Messages.CollectionChanged += OnMessagesChanged;
		SynchronizeMessageSubscriptions();
		_isNearBottom = true;

		if (IsLoaded)
		{
			QueueScrollToEnd(force: true);
		}
	}

	private void DetachFromViewModel()
	{
		if (_viewModel is not null)
		{
			_viewModel.Messages.CollectionChanged -= OnMessagesChanged;
		}

		foreach (var message in _subscribedMessages)
		{
			message.PropertyChanged -= OnMessagePropertyChanged;
		}

		_subscribedMessages.Clear();
		_viewModel = null;
	}

	private void SynchronizeMessageSubscriptions()
	{
		if (_viewModel is null)
		{
			return;
		}

		var currentMessages = new HashSet<Message>(_viewModel.Messages);

		foreach (var oldMessage in _subscribedMessages.Except(currentMessages).ToList())
		{
			oldMessage.PropertyChanged -= OnMessagePropertyChanged;
			_subscribedMessages.Remove(oldMessage);
		}

		foreach (var newMessage in currentMessages.Except(_subscribedMessages))
		{
			newMessage.PropertyChanged += OnMessagePropertyChanged;
			_subscribedMessages.Add(newMessage);
		}
	}

	private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		if (_viewModel is null)
		{
			return;
		}

		var wasAtBottom = _isNearBottom;

		if (e.Action == NotifyCollectionChangedAction.Reset)
		{
			// Для Reset .NET обычно не предоставляет OldItems. Поэтому явно
			// сверяем подписки со всей новой коллекцией и снимаем старые.
			SynchronizeMessageSubscriptions();
			_isNearBottom = true;
			QueueScrollToEnd(force: true);
			return;
		}

		if (e.OldItems is not null)
		{
			foreach (Message oldMessage in e.OldItems)
			{
				Unsubscribe(oldMessage);
			}
		}

		if (e.NewItems is not null)
		{
			foreach (Message newMessage in e.NewItems)
			{
				Subscribe(newMessage);
			}
		}

		if (e.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Replace)
		{
			QueueScrollToEnd(force: false, wasNearBottom: wasAtBottom);
		}
	}

	private void Subscribe(Message message)
	{
		if (_subscribedMessages.Add(message))
		{
			message.PropertyChanged += OnMessagePropertyChanged;
		}
	}

	private void Unsubscribe(Message message)
	{
		if (_subscribedMessages.Remove(message))
		{
			message.PropertyChanged -= OnMessagePropertyChanged;
		}
	}

	private void OnMessagePropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName is nameof(Message.Text)
			or nameof(Message.ReasoningText))
		{
			QueueScrollToEnd();
		}
	}

	private void OnMessageScrollChanged(object sender, ScrollChangedEventArgs e)
	{
		const double bottomThreshold = 48.0;
		_isNearBottom = MessageScroll.ScrollableHeight - MessageScroll.VerticalOffset <= bottomThreshold;
	}

	private void QueueScrollToEnd(bool force = false, bool? wasNearBottom = null)
	{
		var shouldScroll = force || (wasNearBottom ?? _isNearBottom);
		if (!shouldScroll || _scrollToEndQueued || !IsLoaded)
		{
			return;
		}

		_scrollToEndQueued = true;
		Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
		{
			_scrollToEndQueued = false;

			// Пользователь мог успеть прокрутить историю вверх, пока операция
			// ожидала Dispatcher. Не перехватываем прокрутку в таком случае.
			if (!IsLoaded || (!force && !_isNearBottom))
			{
				return;
			}

			MessageScroll.ScrollToEnd();
		}));
	}
}