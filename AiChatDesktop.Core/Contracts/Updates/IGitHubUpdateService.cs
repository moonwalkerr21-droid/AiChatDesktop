using AiChatDesktop.Models.Updates;

namespace AiChatDesktop.Services.Interfaces.Updates;

/// <summary>
/// Предоставляет операции получения информации о релизах GitHub.
/// </summary>
public interface IGitHubUpdateService
{
    /// <summary>
    /// Проверяет наличие новой стабильной версии приложения.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Информация о доступном обновлении.</returns>
    Task<UpdateInfo?> CheckForUpdatesAsync(
        CancellationToken cancellationToken);
}