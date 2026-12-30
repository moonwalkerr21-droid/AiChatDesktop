using System.Runtime.InteropServices;

namespace AiChatDesktop.Infrastructure.Windowing;

/// <summary>
/// Экранные координаты.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativePoint
{
	public int X;
	public int Y;
}
