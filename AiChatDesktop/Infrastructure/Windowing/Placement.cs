namespace AiChatDesktop.Infrastructure.Windowing
{
	/// <summary>
	/// Сохранённое положение окна.
	/// </summary>
	/// <param name="X">Положение по горизонтали в пикселях.</param>
	/// <param name="Y">Положение по вертикали в пикселях.</param>
	/// <param name="Width">Ширина в единицах WPF.</param>
	/// <param name="Height">Высота в единицах WPF.</param>
	/// <param name="Scale">Масштаб монитора.</param>
	/// <param name="Maximized">Признак развёрнутого окна.</param>
	internal sealed record Placement(
		int X,
		int Y,
		double Width,
		double Height,
		double Scale,
		bool Maximized
	);
}
