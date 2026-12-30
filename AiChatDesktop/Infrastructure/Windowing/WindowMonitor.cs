using System.Runtime.InteropServices;
using System.Windows;

namespace AiChatDesktop.Infrastructure.Windowing
{
	/// <summary>
	/// Получает границы мониторов в физических пикселях экрана.
	/// </summary>
	internal static class WindowMonitor
	{
		#region Data
		#region Consts
		private const uint MonitorDefaultToNearest = 2;

		private const uint NoZOrder = 0x0004;

		private const uint NoActivate = 0x0010;
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Задаёт размер развёрнутого окна и смещение от начала текущего монитора.
		/// </summary>
		/// <param name="handle">Дескриптор окна.</param>
		/// <param name="parameter">Указатель на структуру MINMAXINFO.</param>
		public static void SetMaximizedBounds(
			nint handle,
			nint parameter
		)
		{
			if (parameter == 0
				|| !TryGetMonitor(MonitorFromWindow(handle, MonitorDefaultToNearest), out var info))
			{
				return;
			}

			var limits = Marshal.PtrToStructure<MinMaxInfo>(parameter);

			limits.MaxPosition.X = info.Work.Left - info.Monitor.Left;
			limits.MaxPosition.Y = info.Work.Top - info.Monitor.Top;
			limits.MaxSize.X = info.Work.Right - info.Work.Left;
			limits.MaxSize.Y = info.Work.Bottom - info.Work.Top;

			Marshal.StructureToPtr(limits, parameter, false);
		}

		/// <summary>
		/// Возвращает рабочую область монитора окна или сохранённого прямоугольника.
		/// </summary>
		/// <param name="handle">Дескриптор окна.</param>
		/// <param name="bounds">Границы окна.</param>
		public static Rect GetWorkArea(
			nint handle,
			Rect? bounds = null
		)
		{
			nint monitor;

			if (bounds is { } saved)
			{
				var rectangle = new NativeRect
				{
					Left = (int)saved.Left,
					Top = (int)saved.Top,
					Right = (int)saved.Right,
					Bottom = (int)saved.Bottom
				};

				monitor = MonitorFromRect(ref rectangle, MonitorDefaultToNearest);
			}
			else
			{
				monitor = MonitorFromWindow(handle, MonitorDefaultToNearest);
			}

			return TryGetMonitor(monitor, out var info)
				? info.Work.ToRect()
				: Rect.Empty;
		}

		/// <summary>
		/// Возвращает текущие экранные координаты окна.
		/// </summary>
		/// <param name="handle">Дескриптор окна.</param>
		public static Rect GetBounds(nint handle)
		{
			return GetWindowRect(handle, out var bounds)
				? bounds.ToRect()
				: Rect.Empty;
		}

		/// <summary>
		/// Меняет положение и размер окна без изменения фокуса и порядка окон.
		/// </summary>
		/// <param name="handle">Дескриптор окна.</param>
		/// <param name="bounds">Границы окна.</param>
		public static void SetBounds(
			nint handle,
			Rect bounds
		)
		{
			SetWindowPos(
				handle,
				0,
				(int)bounds.Left,
				(int)bounds.Top,
				(int)bounds.Width,
				(int)bounds.Height,
				NoZOrder | NoActivate);
		}
		#endregion

		#region Private
		private static bool TryGetMonitor(
			nint monitor,
			out MonitorInfo info
		)
		{
			info = new MonitorInfo
			{
				Size = Marshal.SizeOf<MonitorInfo>()
			};

			return monitor != 0
				&& GetMonitorInfo(monitor, ref info)
				&& info.Work.Right > info.Work.Left
				&& info.Work.Bottom > info.Work.Top;
		}

		[DllImport("user32.dll")]
		private static extern nint MonitorFromWindow(
			nint handle,
			uint flags
		);

		[DllImport("user32.dll")]
		private static extern nint MonitorFromRect(
			ref NativeRect rectangle,
			uint flags
		);

		[DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", ExactSpelling = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool GetMonitorInfo(
			nint monitor,
			ref MonitorInfo info
		);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool GetWindowRect(
			nint handle,
			out NativeRect rectangle
		);

		[DllImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool SetWindowPos(
			nint handle,
			nint insertAfter,
			int x,
			int y,
			int width,
			int height,
			uint flags
		);
		#endregion
	}
}
