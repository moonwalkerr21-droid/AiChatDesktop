using System.Collections.ObjectModel;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Providers.Networking;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiChatDesktop.ViewModels.Dialogs
{
	/// <summary>
	/// ViewModel окна настроек.
	/// </summary>
	public partial class SettingsViewModel : ObservableObject
	{
		#region Data
		#region Fields
		private readonly ISettingsService _settingsService;

		private readonly SidebarViewModel _sidebar;

		[ObservableProperty]
		private AppSettings? _selectedProfile;

		[ObservableProperty]
		private string _profileName = string.Empty;

		[ObservableProperty]
		private ApiSourceType _apiSource;

		[ObservableProperty]
		private ProviderType _customApiFormat;

		[ObservableProperty]
		private bool _allowUnlistedWebSearch;

		[ObservableProperty]
		private bool _allowUnlistedVision;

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
		#endregion

		#region Properties
		/// <summary>
		/// Редактируемые копии подключений.
		/// </summary>
		public ObservableCollection<AppSettings> Profiles
		{
			get;
		} = new();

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
		/// Доступные форматы пользовательского API.
		/// </summary>
		public IReadOnlyList<ProviderType> AvailableCustomFormats
		{
			get;
		} = new[]
		{
			ProviderType.OpenAiCompatible,
			ProviderType.Anthropic
		};

		/// <summary>
		/// Доступные режимы хранения API-ключа.
		/// </summary>
		public IReadOnlyList<SecretStorageMode> AvailableSecretStorageModes
		{
			get;
		} = new[]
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
		/// Инициализирует экземпляр типа <see cref="SettingsViewModel" />.
		/// </summary>
		/// <param name="settingsService">Сервис настроек.</param>
		/// <param name="sidebar">Боковая панель с историей чатов.</param>
		public SettingsViewModel(
			ISettingsService settingsService,
			SidebarViewModel sidebar
		)
		{
			_settingsService = settingsService
				?? throw new ArgumentNullException(nameof(settingsService));
			_sidebar = sidebar
				?? throw new ArgumentNullException(nameof(sidebar));

			foreach (var profile in settingsService.LoadProfiles())
			{
				Profiles.Add(profile);
			}

			SelectedProfile = Profiles.First();
		}
		#endregion

		#region Public
		/// <summary>
		/// Загружает сохранённые настройки.
		/// </summary>
		partial void OnSelectedProfileChanged(AppSettings? value)
		{
			var settings = value;
			if (settings == null)
			{
				return;
			}

			IsApiKeyVisible = false;
			ProfileName = settings.ProfileName;

			ApiSource = settings.ApiSource;
			CustomApiFormat = settings.CustomApiFormat;
			AllowUnlistedWebSearch = settings.AllowUnlistedWebSearch;
			AllowUnlistedVision = settings.AllowUnlistedVision;
			SelectedSecretStorageMode = settings.SecretStorageMode;
			BaseUrl = settings.BaseUrl;
			ApiKey = settings.ApiKey;
			SystemPrompt = settings.SystemPrompt;
			ValidationError = settings.ApiKeyWarning;
		}

		/// <inheritdoc cref="ObservableObject.OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs?)" />
		partial void OnApiSourceChanged(ApiSourceType value)
		{
			OnPropertyChanged(nameof(IsCustomApi));
			OnPropertyChanged(nameof(IsProxyApi));
		}

		partial void OnSelectedSecretStorageModeChanged(SecretStorageMode value)
		{
			OnPropertyChanged(nameof(StorageModeDescription));
		}

		/// <summary>
		/// Сохраняет правки в памяти до подтверждения всего окна.
		/// </summary>
		partial void OnSelectedProfileChanging(AppSettings? value)
		{
			StoreDraft();
		}

		partial void OnProfileNameChanged(string value)
		{
			if (SelectedProfile != null)
			{
				SelectedProfile.ProfileName = value;
			}
		}
		#endregion

		#region Private
		private void StoreDraft()
		{
			if (SelectedProfile is not { } item)
			{
				return;
			}

			item.ProfileName = ProfileName.Trim();
			item.ApiSource = ApiSource;
			item.CustomApiFormat = CustomApiFormat;
			item.AllowUnlistedWebSearch = AllowUnlistedWebSearch;
			item.AllowUnlistedVision = AllowUnlistedVision;
			item.BaseUrl = BaseUrl.Trim();
			item.ApiKey = ApiKey.Trim();
			item.SecretStorageMode = SelectedSecretStorageMode;
			item.SystemPrompt = SystemPrompt;

			if (item.ApiKey.Length > 0)
			{
				item.ApiKeyWarning = null;
			}
		}

		/// <summary>
		/// Создаёт подключение без копирования чужого ключа.
		/// </summary>
		[RelayCommand]
		private void AddProfile()
		{
			var item = new AppSettings
			{
				ProfileId = Guid.NewGuid(),
				ProfileName = $"Профиль {Profiles.Count + 1}"
			};

			Profiles.Add(item);
			SelectedProfile = item;
		}

		/// <summary>
		/// Удаляет только свободные профили.
		/// </summary>
		[RelayCommand]
		private void RemoveProfile()
		{
			if (SelectedProfile is not { } item || Profiles.Count == 1)
			{
				ValidationError = "Нужно оставить хотя бы один профиль.";
				return;
			}

			if (_sidebar.Chats.Any(chat => chat.ProfileId == item.ProfileId))
			{
				ValidationError = "Этот профиль используется в чатах.";
				return;
			}

			SelectedProfile = Profiles.First(profile => profile != item);
			Profiles.Remove(item);
		}

		/// <summary>
		/// Проверяет и сохраняет все профили. Выбранный применяется к новым чатам.
		/// </summary>
		[RelayCommand]
		private void Save()
		{
			StoreDraft();

			if (SelectedProfile == null)
			{
				return;
			}

			var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (var item in Profiles)
			{
				if (string.IsNullOrWhiteSpace(item.ProfileName) || !names.Add(item.ProfileName))
				{
					ValidationError = "У каждого профиля должно быть уникальное имя.";
					return;
				}

				if (string.IsNullOrWhiteSpace(item.ApiKey) && (item.ApiKeyWarning != null
					|| item == SelectedProfile || item.ProfileId != Guid.Empty))
				{
					ValidationError = $"Укажите ключ профиля «{item.ProfileName}».";
					return;
				}

				if (item.ApiSource == ApiSourceType.CustomApi && item.ApiKey.Length > 0)
				{
					if (!ApiBaseUrlValidator.TryNormalize(item.BaseUrl, out var url, out var error))
					{
						ValidationError = $"{item.ProfileName} · {error}";
						return;
					}

					item.BaseUrl = url;
				}
			}

			try
			{
				_settingsService.SaveProfiles(Profiles, SelectedProfile.ProfileId);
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
}
