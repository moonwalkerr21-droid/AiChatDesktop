using AiChatDesktop.Infrastructure.Networking;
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
	#region Data
	private readonly ISettingsService _settingsService;

	[ObservableProperty]
	private ApiSourceType _apiSource;

	[ObservableProperty]
	private ProviderType _customApiFormat;

	[ObservableProperty]
	private SecretStorageMode _selectedSecretStorageMode = SecretStorageMode.DpapiCurrentUser;

	[ObservableProperty]
	private string _baseUrl = string.Empty;

	[ObservableProperty]
	private string _apiKey = string.Empty;

	[ObservableProperty]
	private string _systemPrompt = string.Empty;

	[ObservableProperty]
	private bool _isApiKeyVisible;

	[ObservableProperty]
	private string? _validationError;
	#endregion

	#region Properties
	/// <summary>
	/// Доступные источники API.
	/// </summary>
	public IReadOnlyList<ApiSourceType> AvailableApiSources { get; } = new[]
	{
		ApiSourceType.CustomApi,
		ApiSourceType.ProxyApi
	};

	/// <summary>
	/// Доступные форматы пользовательского API.
	/// </summary>
	public IReadOnlyList<ProviderType> AvailableCustomFormats { get; } = new[]
	{
		ProviderType.OpenAiCompatible,
		ProviderType.Anthropic
	};

	/// <summary>
	/// Доступные режимы хранения API-ключа.
	/// </summary>
	public IReadOnlyList<SecretStorageMode> AvailableSecretStorageModes { get; } = new[]
	{
		SecretStorageMode.DpapiCurrentUser,
		SecretStorageMode.PortablePlainText
	};

	/// <summary>
	/// Возвращает признак выбора собственного API.
	/// </summary>
	public bool IsCustomApi => ApiSource == ApiSourceType.CustomApi;

	/// <summary>
	/// Возвращает признак выбора ProxyAPI.
	/// </summary>
	public bool IsProxyApi => ApiSource == ApiSourceType.ProxyApi;

	/// <summary>
	/// Описание выбранного режима хранения API-ключа.
	/// </summary>
	public string StorageModeDescription => SelectedSecretStorageMode switch
	{
		SecretStorageMode.DpapiCurrentUser =>
			"Рекомендуется. Ключ шифруется Windows DPAPI и доступен только текущей учётной записи Windows. При переносе на другой компьютер ключ потребуется ввести повторно.",

		SecretStorageMode.PortablePlainText =>
			"ВНИМАНИЕ: только API-ключ будет храниться открытым текстом в settings.json. Любой, кто получит файл, сможет прочитать ключ. База чатов всё равно останется зашифрованной DPAPI и привязанной к этой учётной записи Windows.",

		_ => string.Empty
	};
	#endregion

	#region Events
	/// <summary>
	/// Возникает после успешного сохранения настроек.
	/// </summary>
	public event EventHandler? Saved;

	/// <summary>
	/// Возникает при отмене изменений настроек.
	/// </summary>
	public event EventHandler? Cancelled;
	#endregion

	#region .ctor
	/// <summary>
	/// Инициализирует экземпляр типа <see cref="SettingsViewModel"/>.
	/// </summary>
	/// <param name="settingsService">Сервис настроек.</param>
	public SettingsViewModel(ISettingsService settingsService)
	{
		_settingsService = settingsService;
		Load();
	}
	#endregion

	#region Public
	/// <summary>
	/// Загружает сохранённые настройки.
	/// </summary>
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

	/// <inheritdoc cref="ObservableObject.OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs?)"/>
	partial void OnApiSourceChanged(ApiSourceType value)
	{
		OnPropertyChanged(nameof(IsCustomApi));
		OnPropertyChanged(nameof(IsProxyApi));
	}

	partial void OnSelectedSecretStorageModeChanged(SecretStorageMode value)
	{
		OnPropertyChanged(nameof(StorageModeDescription));
	}
	#endregion

	#region Private
	/// <summary>
	/// Сохраняет настройки после проверки введённых значений.
	/// </summary>
	[RelayCommand]
	private void Save()
	{
		var normalizedBaseUrl = BaseUrl.Trim();

		if (ApiSource == ApiSourceType.CustomApi)
		{
			if (!ApiBaseUrlValidator.TryNormalize(
				BaseUrl,
				out normalizedBaseUrl,
				out var errorMessage))
			{
				ValidationError = errorMessage;
				return;
			}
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
				BaseUrl = normalizedBaseUrl,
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

	/// <summary>
	/// Отменяет изменения настроек.
	/// </summary>
	[RelayCommand]
	private void Cancel()
	{
		Cancelled?.Invoke(this, EventArgs.Empty);
	}
	#endregion
}