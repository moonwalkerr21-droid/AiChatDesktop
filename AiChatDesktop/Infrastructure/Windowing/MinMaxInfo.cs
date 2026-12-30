using System.Runtime.InteropServices;

namespace AiChatDesktop.Infrastructure.Windowing;

/// <summary>
/// Ограничения размеров окна.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MinMaxInfo
{
	public NativePoint Reserved;
	public NativePoint MaxSize;
	public NativePoint MaxPosition;
	public NativePoint MinTrackSize;
	public NativePoint MaxTrackSize;
}
