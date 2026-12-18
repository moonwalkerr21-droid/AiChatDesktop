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
	private readonly ISettingsService _settingsService;
	private readonly IProxyCatalogService _proxyCatalogService;

	private IReadOnlyList<ProxyModelInfo> _allProxyModels = new List<ProxyModelInfo>();

	[ObservableProperty]
	private bool _isProxyMode;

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

	/// <summary>
	/// Событие запроса закрытия диалога с результатом.
	/// </summary>
	public event EventHandler<bool>? DialogResultRequested;

	/// <summary>
	/// Инициализирует экземпляр типа <see cref="NewChatDialogViewModel"/>.
	/// </summary>
	public NewChatDialogViewModel(
		ISettingsService settingsService,
		IProxyCatalogService proxyCatalogService)
	{
		_settingsService = settingsService;
		_proxyCatalogService = proxyCatalogService;

		var settings = _settingsService.Load();
		_isProxyMode = settings.ApiSource == ApiSourceType.ProxyApi;
		SelectedProvider = settings.CustomApiFormat;
		CustomFormatDisplay = settings.CustomApiFormat == ProviderType.Anthropic
			? "Anthropic Messages API"
			: "OpenAI-совместимый API";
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

		IsLoadingCatalog = true;
		ErrorMessage = null;
		try
		{
			_allProxyModels = await _proxyCatalogService.GetCatalogAsync(CancellationToken.None);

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
			ErrorMessage = ex.Message;
		}
		finally
		{
			IsLoadingCatalog = false;
		}
	}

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

		SelectedModelId = value.CatalogId;
		SelectedProvider = value.ApiFormat;
	}

	[RelayCommand]
	private void Ok()
	{
		if (string.IsNullOrWhiteSpace(SelectedModelId))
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
}