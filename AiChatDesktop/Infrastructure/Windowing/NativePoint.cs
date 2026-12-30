using System.Runtime.InteropServices;

namespace AiChatDesktop.Infrastructure.Windowing
{
	/// <summary>
	/// Экранные координаты.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	internal struct NativePoint
	{
		/// <summary>
		/// Задаёт горизонтальную координату.
		/// </summary>
		public int X;
		/// <summary>
		/// Задаёт вертикальную координату.
		/// </summary>
		public int Y;
	}
}
