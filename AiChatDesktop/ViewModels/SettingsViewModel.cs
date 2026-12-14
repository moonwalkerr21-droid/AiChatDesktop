using AiChatDesktop.Models.Enums;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel окна настроек.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private string _baseUrl = string.Empty;

    [ObservableProperty]
    private string _apiKey = string.Empty;

    [ObservableProperty]
    private string _systemPrompt = string.Empty;

    [ObservableProperty]
    private string? _validationError;

    /// <summary>
    /// Событие успешного сохранения настроек.
    /// </summary>
    public event EventHandler? Saved;

    /// <summary>
    /// Событие отмены редактирования.
    /// </summary>
    public event EventHandler? Cancelled;

    /// <summary>
    /// Создает ViewModel и загружает текущие настройки.
    /// </summary>
    public SettingsViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
        Load();
    }

    private void Load()
    {
        var settings = _settingsService.Load();
        BaseUrl = settings.BaseUrl;
        ApiKey = settings.ApiKey;
        SystemPrompt = settings.SystemPrompt;
    }

    [RelayCommand]
    private void Save()
    {
        if (string.IsNullOrWhiteSpace(BaseUrl))
        {
            ValidationError = "Укажите BaseUrl.";
            return;
        }

        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            ValidationError = "Укажите ApiKey.";
            return;
        }

        try
        {
            var settings = _settingsService.Load();
            settings.BaseUrl = BaseUrl.Trim();
            settings.ApiKey = ApiKey.Trim();
            settings.SystemPrompt = SystemPrompt;
            _settingsService.Save(settings);

            ValidationError = null;
            Saved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            ValidationError = ex.Message;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        Cancelled?.Invoke(this, EventArgs.Empty);
    }
}
