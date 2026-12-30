using System.Runtime.InteropServices;
using System.Windows;

namespace AiChatDesktop.Infrastructure.Windowing;

/// <summary>
/// Границы окна или монитора.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeRect
{
	public int Left;
	public int Top;
	public int Right;
	public int Bottom;

	public readonly Rect ToRect()
	{
		return Right > Left && Bottom > Top
			? new Rect(Left, Top, Right - Left, Bottom - Top)
			: Rect.Empty;
	}
}
