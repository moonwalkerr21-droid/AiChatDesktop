using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AiChatDesktop.Themes
{
	/// <summary>
	/// Согласует системную строку заголовка диалога с тёмным оформлением.
	/// </summary>
	internal static class DialogAppearance
	{
		#region Public
		/// <summary>
		/// Включает тёмный заголовок после создания дескриптора окна.
		/// </summary>
		/// <param name="window">Окно приложения.</param>
		public static void UseDarkCaption(Window window)
		{
			if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
			{
				return;
			}

			window.SourceInitialized += OnSourceInitialized;
		}
		#endregion

		#region Private
		private static void OnSourceInitialized(
			object? sender,
			EventArgs args
		)
		{
			if (sender is not Window window)
			{
				return;
			}

			window.SourceInitialized -= OnSourceInitialized;
			var handle = new WindowInteropHelper(window).Handle;
			var enabled = 1;
			const int immersiveDarkMode = 20;
			const int legacyDarkMode = 19;

			if (DwmSetWindowAttribute(handle, immersiveDarkMode, ref enabled, sizeof(int)) != 0)
			{
				DwmSetWindowAttribute(handle, legacyDarkMode, ref enabled, sizeof(int));
			}
		}

		[DllImport("dwmapi.dll")]
		private static extern int DwmSetWindowAttribute(
			IntPtr handle,
			int attribute,
			ref int value,
			int size
		);
		#endregion
	}
}
