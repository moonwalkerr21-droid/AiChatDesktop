namespace AiChatDesktop.Infrastructure.Windowing;

/// <summary>
/// Сохранённое положение окна.
/// </summary>
// Положение хранится в экранных пикселях, размер в единицах WPF.
internal sealed record Placement(
	int X,
	int Y,
	double Width,
	double Height,
	double Scale,
	bool Maximized);
