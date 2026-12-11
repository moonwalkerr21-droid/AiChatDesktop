using AiChatDesktop.Models;

namespace AiChatDesktop.Services.Interfaces;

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
}
