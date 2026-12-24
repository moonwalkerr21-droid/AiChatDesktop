using GitHubAssetDto = AiChatDesktop.Models.Dto.Updates.GitHubAsset;

namespace AiChatDesktop.Models.Updates;

/// <summary>
/// Содержит информацию о доступном обновлении приложения.
/// </summary>
public sealed class UpdateInfo
{
    #region Properties
    /// <summary>
    /// Текущая установленная версия.
    /// </summary>
    public Version CurrentVersion
    {
        get;
    }

    /// <summary>
    /// Доступная версия приложения.
    /// </summary>
    public Version AvailableVersion
    {
        get;
    }

    /// <summary>
    /// Описание изменений релиза.
    /// </summary>
    public string ReleaseNotes
    {
        get;
    }

    /// <summary>
    /// Файл обновления.
    /// </summary>
    public GitHubAssetDto? Asset
    {
        get;
    }

    /// <summary>
    /// Причина недоступности автоматической установки.
    /// </summary>
    public string? InstallationUnavailableMessage
    {
        get;
    }

    /// <summary>
    /// Возвращает признак возможности автоматической установки.
    /// </summary>
    public bool CanInstall => Asset is not null;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует информацию о доступном обновлении.
    /// </summary>
    public UpdateInfo(
        Version currentVersion,
        Version availableVersion,
        string releaseNotes,
        GitHubAssetDto? asset,
        string? installationUnavailableMessage)
    {
        CurrentVersion = currentVersion;
        AvailableVersion = availableVersion;
        ReleaseNotes = releaseNotes;
        Asset = asset;
        InstallationUnavailableMessage = installationUnavailableMessage;
    }
    #endregion
}