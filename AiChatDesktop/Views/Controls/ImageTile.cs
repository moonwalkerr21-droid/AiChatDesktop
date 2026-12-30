using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Services;
using AiChatDesktop.ViewModels;
using AiChatDesktop.Views.Dialogs;

namespace AiChatDesktop.Views.Controls
{
	/// <summary>
	/// Миниатюра изображения с отложенной загрузкой.
	/// </summary>
	public sealed class ImageTile : Button
	{
		#region Data
		#region Fields
		private static readonly SemaphoreSlim _slots = new(2);

		private ScrollViewer? _scroll;

		private CancellationTokenSource? _loading;

		private bool _opening;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует элемент отображения изображения.
		/// </summary>
		public ImageTile()
		{
			Loaded += OnRefresh;

			Unloaded += (_, _) => Reset();

			DataContextChanged += OnImageChanged;

			IsVisibleChanged += OnImageChanged;
		}
		#endregion

		#region Overrided
		/// <inheritdoc />
		protected override async void OnClick()
		{
			await OpenImageAsync();
		}
		#endregion

		#region Private
		private async Task OpenImageAsync()
		{
			if (_opening
				|| DataContext is not Attachment { IsImage: true } file
				|| Window.GetWindow(this) is not { } owner)
			{
				return;
			}

			_opening = true;

			try
			{
				var read = Reader(file);

				var bytes = await Task.Run(read);

				var bitmap = await Task.Run(
					() => ImageAttachmentService.Decode(bytes));

				if (IsLoaded
					&& IsVisible
					&& DataContext == file
					&& owner.IsVisible)
				{
					var window = new ImagePreviewWindow(
						file,
						bytes,
						bitmap)
					{
						Owner = owner
					};

					window.ShowDialog();
				}
			}
			catch (Exception ex)
			{
				if (owner.IsVisible)
				{
					MessageBox.Show(
						owner,
						ex.Message,
						"Просмотр изображения");
				}
			}
			finally
			{
				_opening = false;
			}
		}

		/// <summary>
		/// Освобождает миниатюру и отменяет выполняющуюся загрузку.
		/// </summary>
		private void Reset()
		{
			if (_scroll != null)
			{
				_scroll.ScrollChanged -= OnScroll;

				_scroll = null;
			}

			_loading?.Cancel();

			_loading = null;

			Content = null;
		}

		/// <summary>
		/// Обновляет источник изображения и подписки на прокрутку.
		/// </summary>
		private async void OnRefresh(
			object sender,
			EventArgs e
		)
		{
			await RefreshAsync();
		}

		private async void OnImageChanged(
			object sender,
			DependencyPropertyChangedEventArgs e
		)
		{
			await RefreshAsync();
		}

		private async Task RefreshAsync()
		{
			Reset();

			if (!IsLoaded
				|| !IsVisible
				|| DataContext is not Attachment { IsImage: true })
			{
				return;
			}

			for (var node = VisualTreeHelper.GetParent(this);
				node != null;
				node = VisualTreeHelper.GetParent(node))
			{
				if (node is ScrollViewer scroll)
				{
					_scroll = scroll;

					scroll.ScrollChanged += OnScroll;

					break;
				}
			}

			await LoadVisibleAsync();
		}

		/// <summary>
		/// Обрабатывает изменение положения прокрутки.
		/// </summary>
		private async void OnScroll(
			object sender,
			ScrollChangedEventArgs e
		)
		{
			await LoadVisibleAsync();
		}

		/// <summary>
		/// Возвращает источник бинарных данных изображения.
		/// </summary>
		private Func<byte[]> Reader(Attachment file)
		{
			if (file.PendingImage is { } bytes)
			{
				return () => bytes;
			}

			if (Window.GetWindow(this)?.DataContext is MainViewModel main
				&& file.ImageId is Guid id)
			{
				return main.ChatFeed.GetReader(id);
			}

			throw new InvalidOperationException(
				"Изображение недоступно.");
		}

		/// <summary>
		/// Загружает изображения, расположенные рядом с видимой областью.
		/// </summary>
		private async Task LoadVisibleAsync()
		{
			if (DataContext is not Attachment { IsImage: true } file)
			{
				return;
			}

			if (_scroll != null && _scroll.IsAncestorOf(this))
			{
				var top = TranslatePoint(
					new Point(),
					_scroll).Y;

				if (top > _scroll.ActualHeight + 240
					|| top + ActualHeight < -240)
				{
					_loading?.Cancel();

					_loading = null;

					Content = null;

					return;
				}
			}

			if (_loading != null || Content != null)
			{
				return;
			}

			using (var cancellationTokenSource = new CancellationTokenSource())
			{
				_loading = cancellationTokenSource;

				Content = "…";

				try
				{
					var read = Reader(file);

					await _slots.WaitAsync(cancellationTokenSource.Token);

					try
					{
						var image = await Task.Run(
							() => ImageAttachmentService.Decode(
								read(),
								240),
							cancellationTokenSource.Token);

						if (!cancellationTokenSource.IsCancellationRequested)
						{
							Content = new Image
							{
								Source = image,
								Width = Width - 8,
								Height = Height - 8,
								Stretch = Stretch.Uniform
							};
						}
					}
					finally
					{
						_slots.Release();
					}
				}
				catch (Exception)
				{
					if (!cancellationTokenSource.IsCancellationRequested)
					{
						Content = "Нет фото";
					}
				}
				finally
				{
					if (_loading == cancellationTokenSource)
					{
						_loading = null;
					}
				}
			}
		}
		#endregion
	}
}
