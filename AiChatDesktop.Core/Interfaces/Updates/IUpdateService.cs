using AiChatDesktop.Core.Models;

namespace AiChatDesktop.Core.Interfaces.Updates;

/// <summary>
/// Предоставляет операции проверки и установки обновлений приложения.
/// </summary>
public interface IUpdateService
{
    /// <summary>
    /// Проверяет наличие новой версии приложения.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Информация об обновлении или <see langword="null"/>, если обновление отсутствует.</returns>
    Task<UpdateInfo?> CheckForUpdatesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Загружает, проверяет и подготавливает обновление к установке.
    /// </summary>
    /// <param name="update">Информация об обновлении.</param>
    /// <param name="keepSettings">Признак сохранения существующих настроек.</param>
    /// <param name="progress">Получатель информации о прогрессе.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task InstallUpdateAsync(
        UpdateInfo update,
        bool keepSettings,
        IProgress<UpdateProgressInfo>? progress,
        CancellationToken cancellationToken);
}