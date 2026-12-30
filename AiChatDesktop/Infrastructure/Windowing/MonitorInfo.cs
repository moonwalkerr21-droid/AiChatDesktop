using System.Runtime.InteropServices;

namespace AiChatDesktop.Infrastructure.Windowing;

/// <summary>
/// Сведения о рабочей области монитора.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MonitorInfo
{
	public int Size;
	public NativeRect Monitor;
	public NativeRect Work;
	public uint Flags;
}
