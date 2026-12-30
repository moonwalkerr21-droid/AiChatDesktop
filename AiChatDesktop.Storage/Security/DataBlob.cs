using System.Runtime.InteropServices;

namespace AiChatDesktop.Storage.Security
{
	/// <summary>
	/// Буфер Windows DPAPI.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	internal struct DataBlob
	{
		/// <summary>
		/// Задаёт размер буфера в байтах.
		/// </summary>
		public int Length;
		/// <summary>
		/// Указывает на начало буфера.
		/// </summary>
		public IntPtr Data;
	}
}
