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
    private const string DefaultAnthropicUrl = "https://proxyapi.ru";
    private const string DefaultOpenAiUrl = "https://api.deepseek.com";

    private readonly ISettingsService _settingsService;

    /// <summary>
    /// Список доступных провайдеров для ComboBox.
    /// </summary>
    public IReadOnlyList<ProviderType> AvailableProviders
    {
        get;
    } = new List<ProviderType> { ProviderType.Anthropic, ProviderType.OpenAiCompatible };

    [ObservableProperty]
    private ProviderType _selectedProvider;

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
    /// Инициализирует экземпляр типа <see cref="SettingsViewModel"/>.
    /// </summary>
    /// <param name="settingsService">Сервис настроек приложения.</param>
    public SettingsViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
        Load();
    }

    private void Load()
    {
        var settings = _settingsService.Load();
        SelectedProvider = settings.Provider;
        BaseUrl = settings.BaseUrl;
        ApiKey = settings.ApiKey;
        SystemPrompt = settings.SystemPrompt;
    }

    partial void OnSelectedProviderChanged(ProviderType value)
    {
        if (string.IsNullOrWhiteSpace(BaseUrl) ||
            BaseUrl == DefaultAnthropicUrl ||
            BaseUrl == DefaultOpenAiUrl)
        {
            BaseUrl = value == ProviderType.Anthropic ? DefaultAnthropicUrl : DefaultOpenAiUrl;
        }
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
            settings.Provider = SelectedProvider;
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
