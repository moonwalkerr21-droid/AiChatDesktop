using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AiChatDesktop.Core.Common;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Storage.Persistence;
using AiChatDesktop.Storage.Security;

namespace AiChatDesktop.Storage.Services
{
	/// <summary>
	/// Читает и сохраняет пользовательские настройки.
	/// </summary>
	public class SettingsService : ISettingsService
	{
		#region Data
		#region Consts
		private const string SettingsFileName = "settings.json";

		private const string DpapiMarker = "dpapi-v1";

		private const string PlainTextMarker = "plain-v1";
		#endregion

		#region Fields
		private static readonly JsonSerializerOptions _serializerOptions = new()
		{
			WriteIndented = true,
			PropertyNameCaseInsensitive = true
		};

		private readonly object _syncRoot = new();

		private readonly string _settingsPath;

		private List<AppSettings>? _profiles;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует экземпляр типа <see cref="SettingsService" />.
		/// </summary>
		public SettingsService()
		{
			_settingsPath = Path.Combine(
				AppContext.BaseDirectory,
				SettingsFileName);
		}
		#endregion

		#region Private
		/// <summary>
		/// Загружает настройки с диска и расшифровывает API-ключ.
		/// </summary>
		private List<AppSettings> LoadFromDisk()
		{
			if (!File.Exists(_settingsPath))
			{
				return [new AppSettings()];
			}

			try
			{
				var json = File.ReadAllText(_settingsPath);

				var persisted = JsonSerializer.Deserialize<PersistedSettings>(
					json,
					_serializerOptions)
					?? throw new InvalidDataException(
						"Файл настроек пуст или содержит некорректный JSON.");

				var records = new List<PersistedSettings>
				{
					persisted
				};
				records.AddRange(persisted.OtherProfiles ?? []);
				var profiles = records.Select(Decode).ToList();

				if (profiles.Select(item => item.ProfileId).Distinct().Count() != profiles.Count)
				{
					throw new InvalidDataException("Обнаружены повторяющиеся идентификаторы профилей.");
				}

				if (records.Any(item => string.IsNullOrWhiteSpace(item.ApiKeyProtection))
					&& profiles.All(item => item.ApiKeyWarning == null))
				{
					SaveToDisk(profiles);
				}

				return profiles;
			}
			catch (Exception ex) when (ex is IOException
				or UnauthorizedAccessException
				or JsonException
				or InvalidDataException
				or CryptographicException
				or PlatformNotSupportedException
				or Win32Exception)
			{
				throw new StorageException(
					"Не удалось загрузить настройки.",
					ex);
			}
		}

		/// <summary>
		/// Преобразует сохранённый профиль в настройки подключения.
		/// </summary>
		private static AppSettings Decode(PersistedSettings persisted)
		{
			var settings = new AppSettings
			{
				ProfileId = persisted.ProfileId,
				ProfileName = persisted.ProfileName,
				ApiSource = persisted.ApiSource,
				CustomApiFormat = persisted.CustomApiFormat,
				AllowUnlistedWebSearch = persisted.AllowUnlistedWebSearch,
				AllowUnlistedVision = persisted.AllowUnlistedVision,
				BaseUrl = persisted.BaseUrl ?? string.Empty,
				SystemPrompt = persisted.SystemPrompt ?? string.Empty
			};

			if (string.IsNullOrWhiteSpace(persisted.ApiKeyProtection))
			{
				settings.ApiKey = persisted.ApiKey ?? string.Empty;
				settings.SecretStorageMode = SecretStorageMode.DpapiCurrentUser;

				return settings;
			}

			switch (persisted.ApiKeyProtection)
			{
			case DpapiMarker:
				LoadDpapiSettings(persisted, settings);
				break;

			case PlainTextMarker:
				LoadPlainTextSettings(persisted, settings);
				break;

			default:
				throw new InvalidDataException(
					"Неизвестный формат защиты API-ключа в settings.json.");
			}

			return settings;
		}

		/// <summary>
		/// Загружает настройки с защищённым через DPAPI ключом.
		/// </summary>
		private static void LoadDpapiSettings(
			PersistedSettings persisted,
			AppSettings settings
		)
		{
			if (persisted.SecretStorageMode.HasValue
				&& persisted.SecretStorageMode.Value != SecretStorageMode.DpapiCurrentUser)
			{
				throw new InvalidDataException(
					"Режим хранения API-ключа не совпадает с маркером защиты.");
			}

			settings.SecretStorageMode = SecretStorageMode.DpapiCurrentUser;

			if (string.IsNullOrEmpty(persisted.ApiKey))
			{
				settings.ApiKey = string.Empty;
				return;
			}

			try
			{
				settings.ApiKey = WindowsDpapi.UnprotectString(persisted.ApiKey);
			}
			catch (Exception ex) when (ex is CryptographicException or Win32Exception)
			{
				settings.ApiKey = string.Empty;

				settings.ApiKeyWarning =
					"Не удалось расшифровать сохранённый API-ключ. Возможно, приложение перенесено в другой профиль Windows. Введите ключ заново и сохраните настройки.";
			}
		}

		/// <summary>
		/// Загружает настройки с открытым API-ключом.
		/// </summary>
		private static void LoadPlainTextSettings(
			PersistedSettings persisted,
			AppSettings settings
		)
		{
			if (persisted.SecretStorageMode.HasValue
				&& persisted.SecretStorageMode.Value != SecretStorageMode.PortablePlainText)
			{
				throw new InvalidDataException(
					"Режим хранения API-ключа не совпадает с маркером защиты.");
			}

			settings.SecretStorageMode = SecretStorageMode.PortablePlainText;
			settings.ApiKey = persisted.ApiKey ?? string.Empty;
		}

		/// <summary>
		/// Сериализует и атомарно сохраняет настройки на диск.
		/// </summary>
		private void SaveToDisk(IReadOnlyList<AppSettings> profiles)
		{
			var persisted = Encode(profiles[0]);
			persisted.OtherProfiles = profiles.Skip(1).Select(Encode).ToList();

			var json = JsonSerializer.Serialize(persisted, _serializerOptions);

			AtomicFile.WriteAllText(
				_settingsPath,
				json,
				new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		}

		/// <summary>
		/// Применяет режим хранения ключа отдельно для каждого профиля.
		/// </summary>
		private static PersistedSettings Encode(AppSettings settings)
		{
			if (settings.ApiKeyWarning != null && string.IsNullOrEmpty(settings.ApiKey))
			{
				throw new InvalidDataException($"Введите заново ключ профиля «{settings.ProfileName}».");
			}

			return new PersistedSettings
			{
				ProfileId = settings.ProfileId,
				ProfileName = settings.ProfileName,
				ApiSource = settings.ApiSource,
				CustomApiFormat = settings.CustomApiFormat,
				AllowUnlistedWebSearch = settings.AllowUnlistedWebSearch,
				AllowUnlistedVision = settings.AllowUnlistedVision,
				BaseUrl = settings.BaseUrl ?? string.Empty,
				SystemPrompt = settings.SystemPrompt ?? string.Empty,
				SecretStorageMode = settings.SecretStorageMode,

				ApiKeyProtection = settings.SecretStorageMode switch
				{
					SecretStorageMode.DpapiCurrentUser => DpapiMarker,
					SecretStorageMode.PortablePlainText => PlainTextMarker,
					_ => throw new InvalidDataException(
						"Неизвестный режим хранения API-ключа.")
				},

				ApiKey = string.IsNullOrEmpty(settings.ApiKey)
					? string.Empty
					: settings.SecretStorageMode switch
					{
						SecretStorageMode.DpapiCurrentUser =>
							WindowsDpapi.ProtectString(settings.ApiKey),

						SecretStorageMode.PortablePlainText =>
							settings.ApiKey,

						_ => throw new InvalidDataException(
							"Неизвестный режим хранения API-ключа.")
					}
			};
		}

		/// <summary>
		/// Создаёт независимую копию настроек.
		/// </summary>
		private static AppSettings CloneSettings(AppSettings settings)
		{
			return new AppSettings
			{
				ProfileId = settings.ProfileId,
				ProfileName = settings.ProfileName,
				ApiSource = settings.ApiSource,
				CustomApiFormat = settings.CustomApiFormat,
				AllowUnlistedWebSearch = settings.AllowUnlistedWebSearch,
				AllowUnlistedVision = settings.AllowUnlistedVision,
				BaseUrl = settings.BaseUrl,
				ApiKey = settings.ApiKey,
				SystemPrompt = settings.SystemPrompt,
				SecretStorageMode = settings.SecretStorageMode,
				ApiKeyWarning = settings.ApiKeyWarning
			};
		}
		#endregion

		#region ISettingsService members
		/// <inheritdoc />
		public AppSettings Load()
		{
			lock (_syncRoot)
			{
				_profiles ??= LoadFromDisk();
				return CloneSettings(_profiles[0]);
			}
		}

		/// <inheritdoc />
		public AppSettings LoadProfile(Guid id)
		{
			lock (_syncRoot)
			{
				_profiles ??= LoadFromDisk();
				var profile = _profiles.FirstOrDefault(item => item.ProfileId == id)
					?? throw new InvalidOperationException("Профиль чата не найден. Проверьте настройки.");
				return CloneSettings(profile);
			}
		}

		/// <inheritdoc />
		public IReadOnlyList<AppSettings> LoadProfiles()
		{
			lock (_syncRoot)
			{
				_profiles ??= LoadFromDisk();
				return _profiles.Select(CloneSettings).ToArray();
			}
		}

		/// <inheritdoc />
		public void Save(AppSettings settings)
		{
			lock (_syncRoot)
			{
				var profiles = LoadProfiles().Where(item => item.ProfileId != settings.ProfileId);
				SaveProfiles([settings, .. profiles], settings.ProfileId);
			}
		}

		/// <inheritdoc />
		public void SaveProfiles(
			IReadOnlyList<AppSettings> profiles,
			Guid activeId
		)
		{
			lock (_syncRoot)
			{
				var ordered = profiles.OrderByDescending(item => item.ProfileId == activeId)
					.Select(CloneSettings)
					.ToList();

				if (ordered.Count == 0 || ordered[0].ProfileId != activeId
					|| ordered.Select(item => item.ProfileId).Distinct().Count() != ordered.Count)
				{
					throw new InvalidOperationException("Проверьте выбранное подключение.");
				}

				try
				{
					SaveToDisk(ordered);
					_profiles = ordered;
				}
				catch (Exception ex) when (ex is IOException
					or UnauthorizedAccessException
					or JsonException
					or InvalidDataException
					or CryptographicException
					or PlatformNotSupportedException
					or Win32Exception)
				{
					throw new StorageException(
						"Не удалось безопасно сохранить настройки в settings.json.",
						ex);
				}
			}
		}
		#endregion
	}
}
