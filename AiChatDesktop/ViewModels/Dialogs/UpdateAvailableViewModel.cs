using AiChatDesktop.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AiChatDesktop.ViewModels.Dialogs;

/// <summary>
/// ViewModel уведомления о доступном обновлении.
/// </summary>
public sealed class UpdateAvailableViewModel : ObservableObject
{
    #region Data
    private bool _keepSettings = true;
    #endregion

    #region Properties
    /// <summary>
    /// Информация о доступном обновлении.
    /// </summary>
    public UpdateInfo UpdateInfo
    {
        get;
    }

    /// <summary>
    /// Текущая версия приложения.
    /// </summary>
    public string CurrentVersionText => FormatVersion(UpdateInfo.CurrentVersion);

    /// <summary>
    /// Новая версия приложения.
    /// </summary>
    public string AvailableVersionText => FormatVersion(UpdateInfo.AvailableVersion);

    /// <summary>
    /// Описание изменений релиза.
    /// </summary>
    public string ReleaseNotes => string.IsNullOrWhiteSpace(UpdateInfo.ReleaseNotes)
        ? "Описание изменений не предоставлено."
        : UpdateInfo.ReleaseNotes.Trim();

    /// <summary>
    /// Признак доступности автоматической установки.
    /// </summary>
    public bool CanInstall => UpdateInfo.CanInstall;

    /// <summary>
    /// Причина недоступности автоматической установки.
    /// </summary>
    public string InstallationUnavailableMessage =>
        UpdateInfo.InstallationUnavailableMessage ?? string.Empty;

    /// <summary>
    /// Признак сохранения пользовательских настроек.
    /// </summary>
    public bool KeepSettings
    {
        get => _keepSettings;
        set => SetProperty(ref _keepSettings, value);
    }
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует ViewModel уведомления об обновлении.
    /// </summary>
    public UpdateAvailableViewModel(UpdateInfo updateInfo)
    {
        UpdateInfo = updateInfo
            ?? throw new ArgumentNullException(nameof(updateInfo));
    }
    #endregion

    #region Private
    /// <summary>
    /// Форматирует версию приложения.
    /// </summary>
    private static string FormatVersion(Version version)
    {
        return version.Build >= 0
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : $"{version.Major}.{version.Minor}";
    }
    #endregion
}