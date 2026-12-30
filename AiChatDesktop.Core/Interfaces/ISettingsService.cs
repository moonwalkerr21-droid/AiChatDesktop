using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces;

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
    void Save(AppSettings settings);

    /// <summary>
    /// Возвращает настройки подключения, закреплённого за чатом.
    /// </summary>
    AppSettings LoadProfile(Guid id);

    /// <summary>
    /// Возвращает копии профилей, начиная с активного.
    /// </summary>
    IReadOnlyList<AppSettings> LoadProfiles();

    /// <summary>
    /// Сохраняет все профили одной атомарной записью.
    /// </summary>
    void SaveProfiles(IReadOnlyList<AppSettings> profiles, Guid activeId);
}
