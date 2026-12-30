using System.Runtime.InteropServices;
using System.Windows;

namespace AiChatDesktop.Infrastructure.Windowing
{
	/// <summary>
	/// Границы окна или монитора.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	internal struct NativeRect
	{
		/// <summary>
		/// Задаёт координату левой границы.
		/// </summary>
		public int Left;
		/// <summary>
		/// Задаёт координату верхней границы.
		/// </summary>
		public int Top;
		/// <summary>
		/// Задаёт координату правой границы.
		/// </summary>
		public int Right;
		/// <summary>
		/// Задаёт координату нижней границы.
		/// </summary>
		public int Bottom;

		/// <summary>
		/// Возвращает прямоугольник в координатах WPF.
		/// </summary>
		/// <returns>Границы области.</returns>
		public readonly Rect ToRect()
		{
			return Right > Left && Bottom > Top
				? new Rect(Left, Top, Right - Left, Bottom - Top)
				: Rect.Empty;
		}
	}
}
