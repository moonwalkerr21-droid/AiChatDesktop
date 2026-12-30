using AiChatDesktop.Models;
using AiChatDesktop.Models.Dto.Proxy;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace AiChatDesktop.ViewModels;

/// <summary>
/// ViewModel диалога создания нового чата.
/// </summary>
public partial class NewChatDialogViewModel : ObservableObject
{
	#region Data
	private readonly IModelCapabilitiesService _capabilities;
	private CancellationTokenSource? _loading;
	private bool _initialized;

	[ObservableProperty]
	private AppSettings _selectedProfile = null!;

	private readonly IProxyCatalogService _proxyCatalogService;

	private IReadOnlyList<ProxyModelInfo> _allProxyModels = new List<ProxyModelInfo>();

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsCustomMode))]
	private bool _isProxyMode;
	#endregion

	#region Properties
	/// <summary>
	/// Подключения из настроек, активное расположено первым.
	/// </summary>
	public IReadOnlyList<AppSettings> Profiles
	{
		get;
	}

	/// <summary>
	/// Показывает доступные инструменты для выбранного подключения.
	/// </summary>
	public string Capabilities
	{
		get
		{
			if (string.IsNullOrWhiteSpace(SelectedModelId))
			{
				return string.Empty;
			}

			var source = SelectedProfile.ApiSource;
			var images = _capabilities.SupportsVision(SelectedModelId, SelectedProvider, source);
			var search = _capabilities.SupportsWebSearch(SelectedModelId, SelectedProvider, source);

			return $"Изображения · {(images ? "да" : "нет")}     Поиск · {(search ? "да" : "нет")}";
		}
	}

	/// <summary>
	/// Признак режима «Свой API».
	/// </summary>
	public bool IsCustomMode => !IsProxyMode;

	/// <summary>
	/// Отображаемое название формата API в режиме «Свой API».
	/// </summary>
	public string CustomFormatDisplay
	{
		get;
		private set;
	} = "OpenAI-совместимый API";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Capabilities))]
	private string _selectedModelId = string.Empty;

	/// <summary>
	/// Провайдер, который будет сохранён в чате.
	/// </summary>
	public ProviderType SelectedProvider
	{
		get;
		private set;
	} = ProviderType.OpenAiCompatible;

	/// <summary>
	/// Доступные вендоры в каталоге ProxyAPI.
	/// </summary>
	public ObservableCollection<string> AvailableProxyProviders
	{
		get;
	} = new();

	[ObservableProperty]
	private string? _selectedProxyProvider;

	/// <summary>
	/// Отфильтрованный список моделей для выбранного вендора.
	/// </summary>
	public ObservableCollection<ProxyModelInfo> AvailableModels
	{
		get;
	} = new();

	[ObservableProperty]
	private ProxyModelInfo? _selectedModel;

	[ObservableProperty]
	private bool _isLoadingCatalog;

	[ObservableProperty]
	private string? _errorMessage;
	#endregion

	#region Events
	/// <summary>
	/// Событие запроса закрытия диалога с результатом.
	/// </summary>
	public event EventHandler<bool>? DialogResultRequested;
	#endregion

	#region .ctor
	/// <summary>
	/// Инициализирует экземпляр типа <see cref="NewChatDialogViewModel"/>.
	/// </summary>
	public NewChatDialogViewModel(
		ISettingsService settingsService,
		IProxyCatalogService proxyCatalogService,
		IModelCapabilitiesService capabilities)
	{
		_capabilities = capabilities;
		_proxyCatalogService = proxyCatalogService;
		Profiles = settingsService.LoadProfiles();
		SelectedProfile = Profiles.First();
		_initialized = true;
	}
	#endregion

	#region Private
	partial void OnSelectedProfileChanged(AppSettings value)
	{
		_loading?.Cancel();
		IsLoadingCatalog = false;
		SelectedModelId = string.Empty;
		SelectedProxyProvider = null;
		SelectedModel = null;
		AvailableProxyProviders.Clear();
		AvailableModels.Clear();
		ErrorMessage = null;

		var settings = value;
		IsProxyMode = settings.ApiSource == ApiSourceType.ProxyApi;
		SelectedProvider = settings.CustomApiFormat;
		CustomFormatDisplay = settings.CustomApiFormat == ProviderType.Anthropic
			? "Anthropic Messages API"
			: "OpenAI-совместимый API";
		OnPropertyChanged(nameof(CustomFormatDisplay));

		if (_initialized && IsProxyMode)
		{
			_ = LoadCatalogAsync();
		}
	}
	#endregion

	#region Public
	/// <summary>
	/// Прерывает загрузку каталога при закрытии окна.
	/// </summary>
	public void StopLoading()
	{
		_loading?.Cancel();
	}

	/// <summary>
	/// Загружает каталог моделей ProxyAPI.
	/// </summary>
	[RelayCommand]
	public async Task LoadCatalogAsync()
	{
		if (!IsProxyMode)
		{
			return;
		}

		_loading?.Cancel();
		using var cts = new CancellationTokenSource();
		_loading = cts;
		IsLoadingCatalog = true;
		ErrorMessage = null;
		try
		{
			var catalog = await _proxyCatalogService.GetCatalogAsync(
				SelectedProfile.ProfileId,
				cts.Token);

			if (cts.IsCancellationRequested)
			{
				return;
			}

			_allProxyModels = catalog;

			AvailableProxyProviders.Clear();
			foreach (var provider in _allProxyModels
				.Select(m => m.Provider)
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
			{
				AvailableProxyProviders.Add(provider);
			}

			if (AvailableProxyProviders.Count > 0)
			{
				SelectedProxyProvider = AvailableProxyProviders[0];
			}
		}
		catch (Exception ex)
		{
			if (!cts.IsCancellationRequested)
			{
				ErrorMessage = ex.Message;
			}
		}
		finally
		{
			if (_loading == cts)
			{
				IsLoadingCatalog = false;
				_loading = null;
			}
		}
	}
	#endregion

	#region Private
	partial void OnSelectedProxyProviderChanged(string? value)
	{
		AvailableModels.Clear();
		if (string.IsNullOrWhiteSpace(value))
		{
			SelectedModel = null;
			return;
		}

		foreach (var model in _allProxyModels
			.Where(m => string.Equals(m.Provider, value, StringComparison.OrdinalIgnoreCase))
			.OrderBy(m => m.CatalogId, StringComparer.OrdinalIgnoreCase))
		{
			AvailableModels.Add(model);
		}

		SelectedModel = AvailableModels.FirstOrDefault();
	}

	partial void OnSelectedModelChanged(ProxyModelInfo? value)
	{
		if (value is null)
		{
			return;
		}

		SelectedProvider = value.ApiFormat;
		SelectedModelId = value.CatalogId;
	}

	[RelayCommand]
	private void Ok()
	{
		if (string.IsNullOrWhiteSpace(SelectedModelId) || IsLoadingCatalog || (IsProxyMode && SelectedModel == null))
		{
			if (IsProxyMode)
			{
				ErrorMessage = "Выберите модель из каталога.";
			}
			else
			{
				ErrorMessage = "Введите идентификатор модели.";
			}
			return;
		}

		DialogResultRequested?.Invoke(this, true);
	}

	[RelayCommand]
	private void Cancel()
	{
		DialogResultRequested?.Invoke(this, false);
	}
	#endregion
}
