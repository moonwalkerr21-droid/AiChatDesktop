using AiChatDesktop.Models.Dto.Updates;

namespace AiChatDesktop.Services.Interfaces.Updates;

/// <summary>
/// Предоставляет операции загрузки и проверки архивов обновлений.
/// </summary>
public interface IUpdateDownloadService
{
    /// <summary>
    /// Загружает архив обновления и проверяет его SHA-256.
    /// </summary>
    /// <param name="asset">Файл релиза.</param>
    /// <param name="zipPath">Путь сохранения архива.</param>
    /// <param name="progress">Получатель прогресса загрузки.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task DownloadAsync(
        GitHubAsset asset,
        string zipPath,
        IProgress<double>? progress,
        CancellationToken cancellationToken);
}