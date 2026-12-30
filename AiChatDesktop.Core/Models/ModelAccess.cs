using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Доступность инструментов для конкретной модели и профиля.
	/// </summary>
	/// <param name="CanSendImages">Разрешена отправка изображений.</param>
	/// <param name="IsVisionTrial">Поддержку изображений должен подтвердить сервер.</param>
	/// <param name="SearchRoute">Протокол веб-поиска.</param>
	/// <param name="IsSearchTrial">Поиск разрешён вручную.</param>
	public readonly record struct ModelAccess(
		bool CanSendImages,
		bool IsVisionTrial,
		WebSearchRoute SearchRoute,
		bool IsSearchTrial
	)
	{
		/// <summary>
		/// Показывает, доступен ли переключатель веб-поиска.
		/// </summary>
		public bool CanSearch => SearchRoute != WebSearchRoute.None;
	}
}
