using System.Runtime.InteropServices;

namespace AiChatDesktop.Storage.Security;

/// <summary>
/// Буфер Windows DPAPI.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct DataBlob
{
	public int Length;
	public IntPtr Data;
}
