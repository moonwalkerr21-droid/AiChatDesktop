using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using AiChatDesktop.Core.Models;
using Microsoft.Win32;

namespace AiChatDesktop.Views.Dialogs
{
	/// <summary>
	/// Окно просмотра изображения.
	/// </summary>
	public partial class ImagePreviewWindow : Window
	{
		#region Data
		#region Fields
		private readonly Attachment _file;

		private readonly byte[] _bytes;

		private readonly BitmapSource _bitmap;

		private double _scale = 1;

		private bool _fit = true;
		#endregion
		#endregion

		#region Properties
		private Point Center => new(
			Viewport.ViewportWidth / 2,
			Viewport.ViewportHeight / 2);
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует окно просмотра изображения.
		/// </summary>
		/// <param name="file">Метаданные изображения.</param>
		/// <param name="bytes">Данные изображения.</param>
		/// <param name="bitmap">Декодированное изображение.</param>
		public ImagePreviewWindow(
			Attachment file,
			byte[] bytes,
			BitmapSource bitmap
		)
		{
			_file = file;
			_bytes = bytes;
			_bitmap = bitmap;

			InitializeComponent();

			Title = file.FileName;

			Photo.Source = bitmap;

			Width = Math.Min(
				Width,
				SystemParameters.WorkArea.Width * 0.9);

			Height = Math.Min(
				Height,
				SystemParameters.WorkArea.Height * 0.9);

			Loaded += (_, _) => Fit();
		}
		#endregion

		#region Private
		/// <summary>
		/// Вписывает изображение в доступную область.
		/// </summary>
		private void Fit()
		{
			_fit = true;

			var width = (Viewport.ActualWidth - 16)
				/ _bitmap.PixelWidth;

			var height = (Viewport.ActualHeight - 16)
				/ _bitmap.PixelHeight;

			Scale(Math.Min(
				1,
				Math.Min(width, height)));
		}

		/// <summary>
		/// Применяет заданный масштаб.
		/// </summary>
		private void Scale(double value)
		{
			_scale = Math.Clamp(value, 0.01, 8);

			Photo.Width = _bitmap.PixelWidth * _scale;

			Photo.Height = _bitmap.PixelHeight * _scale;

			ScaleLabel.Content = _scale.ToString("P0");
		}

		/// <summary>
		/// Изменяет масштаб относительно указанной точки.
		/// </summary>
		private void Zoom(
			double factor,
			Point point
		)
		{
			_fit = false;

			var local = Viewport.TranslatePoint(
				point,
				Photo);

			var previous = _scale;

			Scale(_scale * factor);

			Viewport.UpdateLayout();

			var ratio = _scale / previous;

			Viewport.ScrollToHorizontalOffset(
				local.X * ratio - point.X);

			Viewport.ScrollToVerticalOffset(
				local.Y * ratio - point.Y);
		}

		private void OnPlus(
			object sender,
			RoutedEventArgs e
		)
		{
			Zoom(1.2, Center);
		}

		private void OnMinus(
			object sender,
			RoutedEventArgs e
		)
		{
			Zoom(1 / 1.2, Center);
		}

		private void OnFit(
			object sender,
			RoutedEventArgs e
		)
		{
			Fit();
		}

		private void OnResize(
			object sender,
			SizeChangedEventArgs e
		)
		{
			if (_fit && IsLoaded)
			{
				Fit();
			}
		}

		private void OnWheel(
			object sender,
			MouseWheelEventArgs e
		)
		{
			e.Handled = true;

			Zoom(
				e.Delta > 0 ? 1.2 : 1 / 1.2,
				e.GetPosition(Viewport));
		}

		private void OnKey(
			object sender,
			KeyEventArgs e
		)
		{
			if (e.Key == Key.Escape)
			{
				e.Handled = true;

				Close();
			}
			else if (e.Key == Key.C
				&& Keyboard.Modifiers == ModifierKeys.Control)
			{
				e.Handled = true;

				OnCopy(sender, e);
			}
		}

		private void OnCopy(
			object sender,
			RoutedEventArgs e
		)
		{
			try
			{
				Clipboard.SetImage(_bitmap);
			}
			catch (Exception ex)
			{
				MessageBox.Show(
					this,
					ex.Message,
					"Ошибка копирования");
			}
		}

		private async void OnSave(
			object sender,
			RoutedEventArgs e
		)
		{
			await SaveImageAsync();
		}

		private async Task SaveImageAsync()
		{
			var png = _file.MediaType == "image/png";

			var dialog = new SaveFileDialog
			{
				FileName = Path.GetFileName(_file.FileName),

				DefaultExt = png
					? ".png"
					: ".jpg",

				Filter = png
					? "PNG|*.png"
					: "JPEG|*.jpg;*.jpeg"
			};

			try
			{
				if (dialog.ShowDialog(this) == true)
				{
					await File.WriteAllBytesAsync(
						dialog.FileName,
						_bytes);
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show(
					ex.Message,
					"Ошибка сохранения");
			}
		}
		#endregion
	}
}
