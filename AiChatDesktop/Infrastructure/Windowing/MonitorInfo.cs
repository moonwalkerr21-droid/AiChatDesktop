using System.Runtime.InteropServices;

namespace AiChatDesktop.Infrastructure.Windowing
{
	/// <summary>
	/// Сведения о рабочей области монитора.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	internal struct MonitorInfo
	{
		/// <summary>
		/// Задаёт размер структуры в байтах.
		/// </summary>
		public int Size;
		/// <summary>
		/// Описывает границы монитора.
		/// </summary>
		public NativeRect Monitor;
		/// <summary>
		/// Описывает рабочую область монитора.
		/// </summary>
		public NativeRect Work;
		/// <summary>
		/// Содержит флаги монитора.
		/// </summary>
		public uint Flags;
	}
}
