using AiChatDesktop.Infrastructure;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using System.ComponentModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AiChatDesktop.Services;

/// <summary>
/// Читает и сохраняет пользовательские настройки.
/// </summary>
public class SettingsService : ISettingsService
{
    #region Data
    private const string SettingsFileName = "settings.json";
    private const string DpapiMarker = "dpapi-v1";
    private const string PlainTextMarker = "plain-v1";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly object _syncRoot = new();
    private readonly string _settingsPath;

    private AppSettings? _cachedSettings;

    /// <summary>
    /// Представляет сохранённые настройки приложения.
    /// </summary>
    private sealed class PersistedSettings
    {
        public ApiSourceType ApiSource { get; set; } = ApiSourceType.CustomApi;
        public ProviderType CustomApiFormat { get; set; } = ProviderType.OpenAiCompatible;
        public string ApiKey { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = string.Empty;
        public string SystemPrompt { get; set; } = string.Empty;
        public SecretStorageMode? SecretStorageMode { get; set; }
        public string? ApiKeyProtection { get; set; }
    }
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует экземпляр типа <see cref="SettingsService"/>.
    /// </summary>
    public SettingsService()
    {
        _settingsPath = Path.Combine(
            AppContext.BaseDirectory,
            SettingsFileName);
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public AppSettings Load()
    {
        lock (_syncRoot)
        {
            _cachedSettings ??= LoadFromDisk();

            return CloneSettings(_cachedSettings);
        }
    }

    /// <inheritdoc />
    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        lock (_syncRoot)
        {
            try
            {
                SaveToDisk(settings);

                _cachedSettings = CloneSettings(settings);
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

    #region Private
    /// <summary>
    /// Загружает настройки с диска и расшифровывает API-ключ.
    /// </summary>
    private AppSettings LoadFromDisk()
    {
        if (!File.Exists(_settingsPath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(_settingsPath);

            var persisted = JsonSerializer.Deserialize<PersistedSettings>(
                json,
                SerializerOptions)
                ?? throw new InvalidDataException(
                    "Файл настроек пуст или содержит некорректный JSON.");

            var settings = new AppSettings
            {
                ApiSource = persisted.ApiSource,
                CustomApiFormat = persisted.CustomApiFormat,
                BaseUrl = persisted.BaseUrl ?? string.Empty,
                SystemPrompt = persisted.SystemPrompt ?? string.Empty
            };

            if (string.IsNullOrWhiteSpace(persisted.ApiKeyProtection))
            {
                settings.ApiKey = persisted.ApiKey ?? string.Empty;
                settings.SecretStorageMode = SecretStorageMode.DpapiCurrentUser;

                SaveToDisk(settings);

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
    /// Загружает настройки с защищённым через DPAPI ключом.
    /// </summary>
    private static void LoadDpapiSettings(
        PersistedSettings persisted,
        AppSettings settings)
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
        AppSettings settings)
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
    private void SaveToDisk(AppSettings settings)
    {
        var persisted = new PersistedSettings
        {
            ApiSource = settings.ApiSource,
            CustomApiFormat = settings.CustomApiFormat,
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

        var json = JsonSerializer.Serialize(
            persisted,
            SerializerOptions);

        AtomicFile.WriteAllText(
            _settingsPath,
            json,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    /// <summary>
    /// Создаёт независимую копию настроек.
    /// </summary>
    private static AppSettings CloneSettings(AppSettings settings)
    {
        return new AppSettings
        {
            ApiSource = settings.ApiSource,
            CustomApiFormat = settings.CustomApiFormat,
            BaseUrl = settings.BaseUrl,
            ApiKey = settings.ApiKey,
            SystemPrompt = settings.SystemPrompt,
            SecretStorageMode = settings.SecretStorageMode,
            ApiKeyWarning = settings.ApiKeyWarning
        };
    }
    #endregion
}