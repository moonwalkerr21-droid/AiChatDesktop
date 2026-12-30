using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces
{
	/// <summary>
	/// Сервис загрузки и сохранения настроек приложения.
	/// </summary>
	public interface ISettingsService
	{
		/// <summary>
		/// Загружает настройки или возвращает значения по умолчанию.
		/// </summary>
		AppSettings Load();

		/// <summary>
		/// Сохраняет настройки.
		/// </summary>
		/// <param name="settings">Настройки подключения.</param>
		void Save(AppSettings settings);

		/// <summary>
		/// Возвращает настройки подключения, закреплённого за чатом.
		/// </summary>
		/// <param name="id">Идентификатор профиля.</param>
		AppSettings LoadProfile(Guid id);

		/// <summary>
		/// Возвращает копии профилей, начиная с активного.
		/// </summary>
		IReadOnlyList<AppSettings> LoadProfiles();

		/// <summary>
		/// Сохраняет все профили одной атомарной записью.
		/// </summary>
		/// <param name="profiles">Профили подключений.</param>
		/// <param name="activeId">Идентификатор активного профиля.</param>
		void SaveProfiles(
			IReadOnlyList<AppSettings> profiles,
			Guid activeId
		);
	}
}
