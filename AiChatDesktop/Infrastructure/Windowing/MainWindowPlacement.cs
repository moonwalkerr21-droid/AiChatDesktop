using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AiChatDesktop.Core.Common;

namespace AiChatDesktop.Infrastructure.Windowing
{
	/// <summary>
	/// Ограничивает окно рабочей областью монитора и восстанавливает его положение.
	/// </summary>
	internal sealed class MainWindowPlacement
	{
		#region Data
		#region Consts
		private const int WmGetMinMaxInfo = 0x0024;

		private const int WmSettingChange = 0x001A;

		private const int WmDisplayChange = 0x007E;

		private const int WmDpiChanged = 0x02E0;

		private const int SetWorkArea = 0x002F;
		#endregion

		#region Fields
		private static readonly string _statePath = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"AiChatDesktop",
			"window-state.json");

		private readonly Window _window;

		private readonly double _minimumWidth;

		private readonly double _minimumHeight;

		private nint _handle;

		private bool _refreshPending;

		private bool _wasMaximized;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует управление положением главного окна.
		/// </summary>
		/// <param name="window">Главное окно.</param>
		public MainWindowPlacement(Window window)
		{
			_window = window;
			_minimumWidth = window.MinWidth;
			_minimumHeight = window.MinHeight;
		}
		#endregion

		#region Public
		/// <summary>
		/// Подключает обработчик оконных сообщений после создания HWND.
		/// </summary>
		public void Initialize()
		{
			_handle = new WindowInteropHelper(_window).Handle;
			var source = HwndSource.FromHwnd(_handle);
			source?.AddHook(WindowProc);

			_window.StateChanged += OnStateChanged;
			_window.Closed += OnClosed;

			var saved = Load();
			if (saved is not null)
			{
				// Сначала перемещаем окно на выбранный монитор, чтобы получить его DPI.
				var target = new Rect(
					saved.X,
					saved.Y,
					Math.Round(saved.Width * saved.Scale),
					Math.Round(saved.Height * saved.Scale));
				var area = WindowMonitor.GetWorkArea(_handle, target);

				if (!area.IsEmpty)
				{
					WindowMonitor.SetBounds(_handle, Fit(target, area, 1, 1));
				}
			}

			AdjustBounds(saved, center: saved is null);

			if (saved?.Maximized == true)
			{
				_wasMaximized = true;
				_window.WindowState = WindowState.Maximized;
			}
		}

		/// <summary>
		/// Сохраняет обычный размер окна, даже если его закрыли развёрнутым.
		/// </summary>
		public void Save()
		{
			var bounds = _window.RestoreBounds;
			if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
			{
				return;
			}

			var dpi = VisualTreeHelper.GetDpi(_window);
			var placement = new Placement(
				(int)Math.Round(bounds.Left * dpi.DpiScaleX),
				(int)Math.Round(bounds.Top * dpi.DpiScaleY),
				bounds.Width,
				bounds.Height,
				dpi.DpiScaleX,
				_wasMaximized);

			try
			{
				AtomicFile.WriteAllText(_statePath, JsonSerializer.Serialize(placement));
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
			{
				Trace.TraceWarning("Не удалось сохранить положение окна. {0}", ex.Message);
			}
		}
		#endregion

		#region Private
		private static Placement? Load()
		{
			try
			{
				if (!File.Exists(_statePath))
				{
					return null;
				}

				var saved = JsonSerializer.Deserialize<Placement>(File.ReadAllText(_statePath));

				if (saved is null
					|| !double.IsFinite(saved.Width) || !double.IsFinite(saved.Height)
					|| !double.IsFinite(saved.Scale) || saved.Scale is < 0.5 or > 10
					|| saved.Width <= 0 || saved.Height <= 0
					|| saved.Width > 100_000 || saved.Height > 100_000
					|| Math.Abs((long)saved.X) > 1_000_000 || Math.Abs((long)saved.Y) > 1_000_000)
				{
					return null;
				}

				return saved;
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
			{
				Trace.TraceWarning("Не удалось восстановить положение окна. {0}", ex.Message);
				return null;
			}
		}

		private nint WindowProc(
			nint handle,
			int message,
			nint wParam,
			nint lParam,
			ref bool handled
		)
		{
			switch (message)
			{
			case WmGetMinMaxInfo:
			// Оставляем WPF возможность применить MinWidth и MinHeight.
					WindowMonitor.SetMaximizedBounds(handle, lParam);
				break;

			case WmDpiChanged:
			case WmDisplayChange:
			case WmSettingChange when wParam == SetWorkArea:
				QueueRefresh();
				break;
			}

			return 0;
		}

		private void OnStateChanged(
			object? sender,
			EventArgs e
		)
		{
			if (_window.WindowState == WindowState.Minimized)
			{
				return;
			}

			_wasMaximized = _window.WindowState == WindowState.Maximized;

			QueueRefresh();
		}

		private void QueueRefresh()
		{
			if (_refreshPending || _handle == 0)
			{
				return;
			}

			_refreshPending = true;
			_window.Dispatcher.InvokeAsync(
				() =>
				{
					_refreshPending = false;
					if (_handle != 0 && _window.WindowState != WindowState.Minimized)
					{
						AdjustBounds();
					}
				},
				DispatcherPriority.Loaded);
		}

		private void AdjustBounds(
			Placement? saved = null,
			bool center = false
		)
		{
			var area = WindowMonitor.GetWorkArea(_handle);
			if (area.IsEmpty)
			{
				return;
			}

			var dpi = VisualTreeHelper.GetDpi(_window);
			_window.MinWidth = Math.Min(_minimumWidth, area.Width / dpi.DpiScaleX);
			_window.MinHeight = Math.Min(_minimumHeight, area.Height / dpi.DpiScaleY);

			var current = WindowMonitor.GetBounds(_handle);
			if (current.IsEmpty)
			{
				return;
			}

			if (_window.WindowState == WindowState.Maximized)
			{
				// Панель задач или монитор могли измениться у уже развёрнутого окна.
				if (current != area)
				{
					WindowMonitor.SetBounds(_handle, area);
				}

				return;
			}

			var target = saved is null
				? current
				: new Rect(
					saved.X,
					saved.Y,
					Math.Round(saved.Width * dpi.DpiScaleX),
					Math.Round(saved.Height * dpi.DpiScaleY));

			var fitted = Fit(
				target,
				area,
				Math.Ceiling(_window.MinWidth * dpi.DpiScaleX),
				Math.Ceiling(_window.MinHeight * dpi.DpiScaleY));

			if (center)
			{
				fitted.X = area.Left + Math.Floor((area.Width - fitted.Width) / 2);
				fitted.Y = area.Top + Math.Floor((area.Height - fitted.Height) / 2);
			}

			if (fitted != current)
			{
				WindowMonitor.SetBounds(_handle, fitted);
			}
		}

		private static Rect Fit(
			Rect bounds,
			Rect area,
			double minimumWidth,
			double minimumHeight
		)
		{
			var width = Math.Clamp(bounds.Width, Math.Min(minimumWidth, area.Width), area.Width);
			var height = Math.Clamp(bounds.Height, Math.Min(minimumHeight, area.Height), area.Height);

			return new Rect(
				Math.Clamp(bounds.Left, area.Left, area.Right - width),
				Math.Clamp(bounds.Top, area.Top, area.Bottom - height),
				width,
				height);
		}

		private void OnClosed(
			object? sender,
			EventArgs e
		)
		{
			_window.StateChanged -= OnStateChanged;
			_window.Closed -= OnClosed;
			HwndSource.FromHwnd(_handle)?.RemoveHook(WindowProc);
			_handle = 0;
		}
		#endregion
	}
}
