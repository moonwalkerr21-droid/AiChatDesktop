using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Themes;
using AiChatDesktop.ViewModels;

namespace AiChatDesktop.Views.Controls
{
	/// <summary>
	/// Виртуализированная лента сообщений с сохранением позиции прокрутки.
	/// </summary>
	public partial class ChatFeedControl : UserControl
	{
		#region Data
		#region Fields
		private readonly Dictionary<Guid, (Guid Id, double Y, double Offset)> _positions = new();

		private ChatFeedViewModel? _viewModel;

		private ScrollViewer? _scroll;

		private VirtualizingStackPanel? _panel;

		private Guid _chat;

		private int _version;

		private bool _restoring;

		private bool _follow = true;

		private DispatcherOperation? _bottom;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует ленту сообщений.
		/// </summary>
		public ChatFeedControl()
		{
			InitializeComponent();

			Loaded += (_, _) => Attach();

			Unloaded += (_, _) => Detach();

			DataContextChanged += (_, _) =>
			{
				if (IsLoaded)
				{
					Detach();

					Attach();
				}
			};
		}
		#endregion

		#region Private
		/// <summary>
		/// Подключает обработчики событий ленты.
		/// </summary>
		private void Attach()
		{
			if (_viewModel != null
				|| DataContext is not ChatFeedViewModel viewModel)
			{
				return;
			}

			Feed.ApplyTemplate();

			_scroll = (ScrollViewer)Feed.Template.FindName(
				"Viewport",
				Feed);

			_panel = (VirtualizingStackPanel)Feed.Template.FindName(
				"Rows",
				Feed);

			_scroll.ScrollChanged += OnScroll;

			_viewModel = viewModel;

			viewModel.PropertyChanged += OnChanged;

			SwitchFeed();
		}

		/// <summary>
		/// Освобождает подписки ленты.
		/// </summary>
		private void Detach()
		{
			Remember();

			_version++;

			_bottom?.Abort();

			_bottom = null;

			if (_viewModel != null)
			{
				_viewModel.PropertyChanged -= OnChanged;
			}

			if (_scroll != null)
			{
				_scroll.ScrollChanged -= OnScroll;
			}

			Feed.ItemsSource = null;

			_viewModel = null;

			_scroll = null;

			_panel = null;

			_chat = Guid.Empty;
		}

		/// <summary>
		/// Обрабатывает замену коллекции сообщений.
		/// </summary>
		private void OnChanged(
			object? sender,
			PropertyChangedEventArgs e
		)
		{
			if (e.PropertyName == nameof(ChatFeedViewModel.Messages))
			{
				SwitchFeed();
			}
		}

		/// <summary>
		/// Запоминает положение текущего чата.
		/// </summary>
		private void Remember()
		{
			if (_chat == Guid.Empty
				|| _scroll == null
				|| _panel == null
				|| _restoring)
			{
				return;
			}

			if (_follow)
			{
				_positions.Remove(_chat);

				return;
			}

			foreach (var row in _panel.Children.OfType<ListBoxItem>())
			{
				if (row.DataContext is not Message message
					|| !row.IsArrangeValid)
				{
					continue;
				}

				var y = row.TranslatePoint(
					new Point(),
					_scroll).Y;

				if (y + row.ActualHeight > 0
					&& y < _scroll.ViewportHeight)
				{
					_positions[_chat] = (
						message.Id,
						y,
						_scroll.VerticalOffset);

					return;
				}
			}

			_positions[_chat] = (
				Guid.Empty,
				0,
				_scroll.VerticalOffset);
		}

		/// <summary>
		/// Переключает коллекцию сообщений и восстанавливает прокрутку.
		/// </summary>
		private void SwitchFeed()
		{
			if (_viewModel == null || _scroll == null)
			{
				return;
			}

			Remember();

			var version = ++_version;

			_bottom?.Abort();

			_bottom = null;

			_chat = _viewModel.ChatId;

			_restoring = true;

			Jump.Visibility = Visibility.Collapsed;

			var messages = _viewModel.Messages;

			Feed.ItemsSource = messages;
			Motion.Enter(Feed, 0, 6);

			_follow = !_positions.TryGetValue(
				_chat,
				out var saved);

			Dispatcher.InvokeAsync(
				() =>
				{
					if (version != _version || _scroll == null)
					{
						return;
					}

					if (_follow)
					{
						_restoring = false;

						QueueBottom();

						return;
					}

					var target = messages.FirstOrDefault(
						message => message.Id == saved.Id);

					if (target != null)
					{
						Feed.ScrollIntoView(target);
					}
					else
					{
						_scroll.ScrollToVerticalOffset(
							saved.Offset);
					}

					Dispatcher.InvokeAsync(
						() =>
						{
							if (version != _version || _scroll == null)
							{
								return;
							}

							if (target != null)
							{
								var row = Feed.ItemContainerGenerator
									.ContainerFromItem(target)
								as ListBoxItem;

								var offset = row == null
									? saved.Offset
									: _scroll.VerticalOffset
									+ row.TranslatePoint(
										new Point(),
										_scroll).Y
								- saved.Y;

								_scroll.ScrollToVerticalOffset(
									Math.Max(0, offset));
							}

							Dispatcher.InvokeAsync(
								() =>
								{
									if (version == _version)
									{
										_restoring = false;

										UpdateFollow();
									}
								},
								DispatcherPriority.Background);
						},
						DispatcherPriority.Loaded);
				},
				DispatcherPriority.Loaded);
		}

		/// <summary>
		/// Обрабатывает прокрутку и изменение высоты ленты.
		/// </summary>
		private void OnScroll(
			object sender,
			ScrollChangedEventArgs e
		)
		{
			if (_restoring
				|| !ReferenceEquals(e.OriginalSource, _scroll))
			{
				return;
			}

			if (_follow
				&& (e.ExtentHeightChange != 0
					|| e.ViewportHeightChange != 0))
			{
				QueueBottom();

				return;
			}

			UpdateFollow();
		}

		/// <summary>
		/// Определяет необходимость автоматической прокрутки.
		/// </summary>
		private void UpdateFollow()
		{
			if (_scroll == null)
			{
				return;
			}

			_follow =
				_scroll.ScrollableHeight
			- _scroll.VerticalOffset <= 32;

			Jump.Visibility = _follow
				? Visibility.Collapsed
				: Visibility.Visible;
		}

		/// <summary>
		/// Планирует переход к последнему сообщению.
		/// </summary>
		private void QueueBottom()
		{
			if (_bottom != null)
			{
				return;
			}

			_bottom = Dispatcher.InvokeAsync(
				() =>
				{
					_bottom = null;

					if (_follow && !_restoring)
					{
						_scroll?.ScrollToEnd();
					}
				},
				DispatcherPriority.Loaded);
		}

		/// <summary>
		/// Выполняет переход к последнему сообщению.
		/// </summary>
		private void OnJump(
			object sender,
			RoutedEventArgs e
		)
		{
			_follow = true;

			_positions.Remove(_chat);

			Jump.Visibility = Visibility.Collapsed;

			QueueBottom();
		}
		#endregion
	}
}
