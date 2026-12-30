namespace AiChatDesktop.Themes
{
	/// <summary>
	/// Компоненты цвета HSV.
	/// </summary>
	internal struct Hsv
	{
		/// <summary>
		/// Задаёт цветовой тон.
		/// </summary>
		public double H;
		/// <summary>
		/// Задаёт насыщенность.
		/// </summary>
		public double S;
		/// <summary>
		/// Задаёт яркость.
		/// </summary>
		public double V;

		/// <summary>
		/// Инициализирует цвет в пространстве HSV.
		/// </summary>
		/// <param name="h">Цветовой тон.</param>
		/// <param name="s">Насыщенность.</param>
		/// <param name="v">Яркость.</param>
		public Hsv(
			double h,
			double s,
			double v
		)
		{
			H = h;
			S = s;
			V = v;
		}
	}
}
