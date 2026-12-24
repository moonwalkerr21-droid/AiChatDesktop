using AiChatDesktop.Models.Updates;
using AiChatDesktop.Services.Interfaces;
using AiChatDesktop.Services.Updates;
using Microsoft.Extensions.Logging;
using System.IO;

namespace AiChatDesktop.Services;

/// <summary>
/// Координирует проверку, загрузку и подготовку обновлений приложения.
/// </summary>
public sealed class UpdateService : IUpdateService
{
    #region Data
    private readonly GitHubUpdateService _gitHubUpdateService;
    private readonly UpdateDownloadService _downloadService;
    private readonly UpdateArchiveValidator _archiveValidator;
    private readonly UpdateInstaller _installer;
    private readonly ILogger<UpdateService> _logger;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует координатор обновлений.
    /// </summary>
    public UpdateService(
        GitHubUpdateService gitHubUpdateService,
        UpdateDownloadService downloadService,
        UpdateArchiveValidator archiveValidator,
        UpdateInstaller installer,
        ILogger<UpdateService> logger)
    {
        _gitHubUpdateService = gitHubUpdateService;
        _downloadService = downloadService;
        _archiveValidator = archiveValidator;
        _installer = installer;
        _logger = logger;
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public Task<UpdateInfo?> CheckForUpdatesAsync(
        CancellationToken cancellationToken)
    {
        return _gitHubUpdateService.CheckForUpdatesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task InstallUpdateAsync(
        UpdateInfo update,
        bool keepSettings,
        IProgress<UpdateProgressInfo>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(update);

        var asset = update.Asset
            ?? throw new InvalidOperationException(
                "Автоматическая установка этого релиза недоступна.");

        if (!UpdateConstants.IsSafeAssetName(asset.Name))
        {
            throw new InvalidOperationException(
                "Имя файла обновления недопустимо.");
        }

        var appDirectory = GetAppDirectory();

        var workDirectory = Path.Combine(
            Path.GetTempPath(),
            $"AiChatDesktopUpdate_{Guid.NewGuid():N}");

        var stagingDirectory = Path.Combine(
            workDirectory,
            "staging");

        var zipPath = Path.Combine(
            workDirectory,
            asset.Name!);

        var updaterStarted = false;

        try
        {
            Directory.CreateDirectory(stagingDirectory);

            progress?.Report(new UpdateProgressInfo(
                "Скачивание обновления...",
                0));

            var downloadProgress = new Progress<double>(value =>
            {
                progress?.Report(new UpdateProgressInfo(
                    "Скачивание обновления...",
                    value * 0.85));
            });

            await _downloadService.DownloadAsync(
                asset,
                zipPath,
                downloadProgress,
                cancellationToken)
                .ConfigureAwait(false);

            progress?.Report(new UpdateProgressInfo(
                "Проверка и распаковка обновления...",
                0.9));

            await Task.Run(
                () => _archiveValidator.ExtractAndPrepare(
                    zipPath,
                    stagingDirectory),
                cancellationToken)
                .ConfigureAwait(false);

            progress?.Report(new UpdateProgressInfo(
                "Подготовка установки...",
                0.95));

            cancellationToken.ThrowIfCancellationRequested();

            _installer.LaunchUpdater(
                stagingDirectory,
                appDirectory,
                keepSettings);

            updaterStarted = true;

            _logger.LogInformation(
                "Обновление {Version} передано отдельному установщику.",
                UpdateConstants.FormatVersion(update.AvailableVersion));
        }
        catch
        {
            _logger.LogError(
                "Не удалось подготовить обновление {Version}.",
                UpdateConstants.FormatVersion(update.AvailableVersion));

            throw;
        }
        finally
        {
            if (!updaterStarted)
            {
                try
                {
                    if (Directory.Exists(workDirectory))
                    {
                        Directory.Delete(workDirectory, recursive: true);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Не удалось удалить временные файлы обновления.");
                }
            }
        }
    }
    #endregion

    #region Private
    /// <summary>
    /// Возвращает абсолютный путь к каталогу приложения.
    /// </summary>
    private static string GetAppDirectory()
    {
        return AppContext.BaseDirectory.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
    }
    #endregion
}