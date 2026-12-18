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

	/// <summary>
	/// Доступные источники API.
	/// </summary>
	public IReadOnlyList<ApiSourceType> AvailableApiSources
	{
		get;
	} = new[]
	{
		ApiSourceType.CustomApi,
		ApiSourceType.ProxyApi
	};

	/// <summary>
	/// Доступные форматы API для режима «Свой API».
	/// </summary>
	public IReadOnlyList<ProviderType> AvailableCustomFormats
	{
		get;
	} = new[]
	{
		ProviderType.OpenAiCompatible,
		ProviderType.Anthropic
	};

	[ObservableProperty]
	private ApiSourceType _apiSource;

	[ObservableProperty]
	private ProviderType _customApiFormat;

	[ObservableProperty]
	private string _baseUrl = string.Empty;

	[ObservableProperty]
	private string _apiKey = string.Empty;

	[ObservableProperty]
	private string _systemPrompt = string.Empty;

	[ObservableProperty]
	private string? _validationError;

	/// <summary>
	/// Признак режима «Свой API» (для скрытия/показа полей в XAML).
	/// </summary>
	public bool IsCustomApi => ApiSource == ApiSourceType.CustomApi;

	/// <summary>
	/// Признак режима «ProxyAPI» (для скрытия/показа полей в XAML).
	/// </summary>
	public bool IsProxyApi => ApiSource == ApiSourceType.ProxyApi;

	/// <summary>
	/// Событие успешного сохранения.
	/// </summary>
	public event EventHandler? Saved;

	/// <summary>
	/// Событие отмены.
	/// </summary>
	public event EventHandler? Cancelled;

	/// <summary>
	/// Инициализирует экземпляр типа <see cref="SettingsViewModel"/>.
	/// </summary>
	public SettingsViewModel(ISettingsService settingsService)
	{
		_settingsService = settingsService;
		Load();
	}

	private void Load()
	{
		var settings = _settingsService.Load();
		ApiSource = settings.ApiSource;
		CustomApiFormat = settings.CustomApiFormat;
		BaseUrl = settings.BaseUrl;
		ApiKey = settings.ApiKey;
		SystemPrompt = settings.SystemPrompt;
	}

	partial void OnApiSourceChanged(ApiSourceType value)
	{
		OnPropertyChanged(nameof(IsCustomApi));
		OnPropertyChanged(nameof(IsProxyApi));
	}

	[RelayCommand]
	private void Save()
	{
		if (ApiSource == ApiSourceType.CustomApi && string.IsNullOrWhiteSpace(BaseUrl))
		{
			ValidationError = "Укажите BaseUrl для своего API.";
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
			settings.ApiSource = ApiSource;
			settings.CustomApiFormat = CustomApiFormat;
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
	private void Cancel() => Cancelled?.Invoke(this, EventArgs.Empty);
}