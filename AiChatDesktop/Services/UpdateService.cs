using AiChatDesktop.Models.Updates;
using AiChatDesktop.Services.Interfaces;
using AiChatDesktop.Services.Interfaces.Updates;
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
    private readonly IGitHubUpdateService _gitHubUpdateService;
    private readonly IUpdateDownloadService _downloadService;
    private readonly IUpdateArchiveValidator _archiveValidator;
    private readonly IUpdateInstaller _installer;
    private readonly ILogger<UpdateService> _logger;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует координатор обновлений.
    /// </summary>
    /// <param name="gitHubUpdateService">Сервис получения релизов.</param>
    /// <param name="downloadService">Сервис загрузки архивов.</param>
    /// <param name="archiveValidator">Сервис проверки архивов.</param>
    /// <param name="installer">Сервис установки.</param>
    /// <param name="logger">Логгер.</param>
    public UpdateService(
        IGitHubUpdateService gitHubUpdateService,
        IUpdateDownloadService downloadService,
        IUpdateArchiveValidator archiveValidator,
        IUpdateInstaller installer,
        ILogger<UpdateService> logger)
    {
        _gitHubUpdateService = gitHubUpdateService
            ?? throw new ArgumentNullException(nameof(gitHubUpdateService));

        _downloadService = downloadService
            ?? throw new ArgumentNullException(nameof(downloadService));

        _archiveValidator = archiveValidator
            ?? throw new ArgumentNullException(nameof(archiveValidator));

        _installer = installer
            ?? throw new ArgumentNullException(nameof(installer));

        _logger = logger
            ?? throw new ArgumentNullException(nameof(logger));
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
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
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