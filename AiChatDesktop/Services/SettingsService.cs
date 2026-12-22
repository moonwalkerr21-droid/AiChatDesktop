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
/// Читает/сохраняет пользовательские настройки. API-ключ шифруется до записи
/// и расшифровывается только при загрузке в память приложения.
/// </summary>
public class SettingsService : ISettingsService
{
	private const string SettingsFileName = "settings.json";
	private const string DpapiMarker = "dpapi-v1";
	private const string PlainTextMarker = "plain-v1";

	private static readonly JsonSerializerOptions SerializerOptions = new()
	{
		WriteIndented = true,
		PropertyNameCaseInsensitive = true
	};

	private readonly string _settingsPath;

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

	/// <summary>Определяет путь к пользовательскому settings.json рядом с приложением.</summary>
	public SettingsService()
	{
		_settingsPath = Path.Combine(AppContext.BaseDirectory, SettingsFileName);
	}

	/// <inheritdoc />
	public AppSettings Load()
	{
		if (!File.Exists(_settingsPath))
		{
			return new AppSettings();
		}

		try
		{
			var json = File.ReadAllText(_settingsPath);
			var persisted = JsonSerializer.Deserialize<PersistedSettings>(json, SerializerOptions)
				?? throw new InvalidDataException("Файл настроек пуст или содержит некорректный JSON.");

			var settings = new AppSettings
			{
				ApiSource = persisted.ApiSource,
				CustomApiFormat = persisted.CustomApiFormat,
				BaseUrl = persisted.BaseUrl ?? string.Empty,
				SystemPrompt = persisted.SystemPrompt ?? string.Empty
			};

			// Старый формат содержал обычный ApiKey и не имел маркера защиты.
			// Считаем его legacy plaintext и сразу переводим на DPAPI.
			if (string.IsNullOrWhiteSpace(persisted.ApiKeyProtection))
			{
				settings.ApiKey = persisted.ApiKey ?? string.Empty;
				settings.SecretStorageMode = SecretStorageMode.DpapiCurrentUser;
				Save(settings);
				return settings;
			}

			switch (persisted.ApiKeyProtection)
			{
				case DpapiMarker:
					if (persisted.SecretStorageMode.HasValue
						&& persisted.SecretStorageMode.Value != SecretStorageMode.DpapiCurrentUser)
					{
						throw new InvalidDataException("Режим хранения API-ключа не совпадает с маркером защиты.");
					}

					settings.SecretStorageMode = SecretStorageMode.DpapiCurrentUser;

					if (string.IsNullOrEmpty(persisted.ApiKey))
					{
						settings.ApiKey = string.Empty;
					}
					else
					{
						try
						{
							settings.ApiKey = WindowsDpapi.UnprotectString(persisted.ApiKey);
						}
						catch (Exception ex) when (ex is CryptographicException or Win32Exception)
						{
							// Настройки остальных полей доступны даже при переносе
							// на другой Windows-профиль. Ключ можно ввести заново.
							settings.ApiKey = string.Empty;
							settings.ApiKeyWarning =
								"Не удалось расшифровать сохранённый API-ключ. Возможно, приложение перенесено в другой профиль Windows. Введите ключ заново и сохраните настройки.";
						}
					}

					break;

				case PlainTextMarker:
					if (persisted.SecretStorageMode.HasValue
						&& persisted.SecretStorageMode.Value != SecretStorageMode.PortablePlainText)
					{
						throw new InvalidDataException("Режим хранения API-ключа не совпадает с маркером защиты.");
					}

					settings.SecretStorageMode = SecretStorageMode.PortablePlainText;
					settings.ApiKey = persisted.ApiKey ?? string.Empty;
					break;

				default:
					throw new InvalidDataException("Неизвестный формат защиты API-ключа в settings.json.");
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

	/// <inheritdoc />
	public void Save(AppSettings settings)
	{
		ArgumentNullException.ThrowIfNull(settings);

		try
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
					_ => throw new InvalidDataException("Неизвестный режим хранения API-ключа.")
				},

				ApiKey = string.IsNullOrEmpty(settings.ApiKey)
					? string.Empty
					: settings.SecretStorageMode switch
					{
						SecretStorageMode.DpapiCurrentUser => WindowsDpapi.ProtectString(settings.ApiKey),
						SecretStorageMode.PortablePlainText => settings.ApiKey,
						_ => throw new InvalidDataException("Неизвестный режим хранения API-ключа.")
					}
			};

			var json = JsonSerializer.Serialize(persisted, SerializerOptions);

			AtomicFile.WriteAllText(
				_settingsPath,
				json,
				new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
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