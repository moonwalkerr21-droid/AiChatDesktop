using AiChatDesktop.Models;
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

	public IReadOnlyList<ApiSourceType> AvailableApiSources { get; } = new[]
	{
		ApiSourceType.CustomApi,
		ApiSourceType.ProxyApi
	};

	public IReadOnlyList<ProviderType> AvailableCustomFormats { get; } = new[]
	{
		ProviderType.OpenAiCompatible,
		ProviderType.Anthropic
	};

	public IReadOnlyList<SecretStorageMode> AvailableSecretStorageModes { get; } = new[]
	{
		SecretStorageMode.DpapiCurrentUser,
		SecretStorageMode.PortablePlainText
	};

	[ObservableProperty] private ApiSourceType _apiSource;
	[ObservableProperty] private ProviderType _customApiFormat;
	[ObservableProperty] private SecretStorageMode _selectedSecretStorageMode = SecretStorageMode.DpapiCurrentUser;
	[ObservableProperty] private string _baseUrl = string.Empty;
	[ObservableProperty] private string _apiKey = string.Empty;
	[ObservableProperty] private string _systemPrompt = string.Empty;
	[ObservableProperty] private bool _isApiKeyVisible;
	[ObservableProperty] private string? _validationError;

	public bool IsCustomApi => ApiSource == ApiSourceType.CustomApi;
	public bool IsProxyApi => ApiSource == ApiSourceType.ProxyApi;

	public string StorageModeDescription => SelectedSecretStorageMode switch
	{
		SecretStorageMode.DpapiCurrentUser =>
			"Рекомендуется. Ключ шифруется Windows DPAPI и доступен только текущей учётной записи Windows. При переносе на другой компьютер ключ потребуется ввести повторно.",

		SecretStorageMode.PortablePlainText =>
			"ВНИМАНИЕ: только API-ключ будет храниться открытым текстом в settings.json. Любой, кто получит файл, сможет прочитать ключ. База чатов всё равно останется зашифрованной DPAPI и привязанной к этой учётной записи Windows.",

		_ => string.Empty
	};

	public event EventHandler? Saved;
	public event EventHandler? Cancelled;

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
		SelectedSecretStorageMode = settings.SecretStorageMode;
		BaseUrl = settings.BaseUrl;
		ApiKey = settings.ApiKey;
		SystemPrompt = settings.SystemPrompt;
		ValidationError = settings.ApiKeyWarning;
	}

	partial void OnApiSourceChanged(ApiSourceType value)
	{
		OnPropertyChanged(nameof(IsCustomApi));
		OnPropertyChanged(nameof(IsProxyApi));
	}

	partial void OnSelectedSecretStorageModeChanged(SecretStorageMode value)
	{
		OnPropertyChanged(nameof(StorageModeDescription));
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
			ValidationError = "Укажите API-ключ.";
			return;
		}

		try
		{
			var settings = new AppSettings
			{
				ApiSource = ApiSource,
				CustomApiFormat = CustomApiFormat,
				SecretStorageMode = SelectedSecretStorageMode,
				BaseUrl = BaseUrl.Trim(),
				ApiKey = ApiKey.Trim(),
				SystemPrompt = SystemPrompt
			};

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