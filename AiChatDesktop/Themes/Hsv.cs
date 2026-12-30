namespace AiChatDesktop.Infrastructure;

/// <summary>
/// Компоненты цвета HSV.
/// </summary>
internal struct Hsv
{
	public double H;
	public double S;
	public double V;

	public Hsv(double h, double s, double v)
	{
		H = h;
		S = s;
		V = v;
	}
}
