using System.Runtime.InteropServices;

namespace AiChatDesktop.Infrastructure.Windowing
{
	/// <summary>
	/// Ограничения размеров окна.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	internal struct MinMaxInfo
	{
		/// <summary>
		/// Содержит зарезервированные Windows данные.
		/// </summary>
		public NativePoint Reserved;
		/// <summary>
		/// Задаёт размер развёрнутого окна.
		/// </summary>
		public NativePoint MaxSize;
		/// <summary>
		/// Задаёт позицию развёрнутого окна.
		/// </summary>
		public NativePoint MaxPosition;
		/// <summary>
		/// Ограничивает минимальный размер окна.
		/// </summary>
		public NativePoint MinTrackSize;
		/// <summary>
		/// Ограничивает максимальный размер окна.
		/// </summary>
		public NativePoint MaxTrackSize;
	}
}
