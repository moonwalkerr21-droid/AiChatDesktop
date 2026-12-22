using AiChatDesktop.Models.Enums;
using System.Text.Json.Serialization;

namespace AiChatDesktop.Models;

/// <summary>
/// Настройки приложения. ApiKey в объекте всегда представлен в расшифрованном виде;
/// шифрование выполняет SettingsService на границе хранения.
/// </summary>
public class AppSettings
{
	/// <summary>Источник API.</summary>
	public ApiSourceType ApiSource { get; set; } = ApiSourceType.CustomApi;

	/// <summary>Формат API, используемый в режиме «Свой API».</summary>
	public ProviderType CustomApiFormat { get; set; } = ProviderType.OpenAiCompatible;

	/// <summary>Базовый URL API-шлюза.</summary>
	public string BaseUrl { get; set; } = string.Empty;

	/// <summary>API-ключ в памяти приложения (не сериализуется напрямую).</summary>
	public string ApiKey { get; set; } = string.Empty;

	/// <summary>Системный промпт, передаваемый в каждом запросе.</summary>
	public string SystemPrompt { get; set; } = string.Empty;

	/// <summary>Режим защиты API-ключа при сохранении.</summary>
	public SecretStorageMode SecretStorageMode { get; set; } = SecretStorageMode.DpapiCurrentUser;

	/// <summary>Временное предупреждение о невозможности расшифровать ключ; не сохраняется.</summary>
	[JsonIgnore]
	public string? ApiKeyWarning { get; set; }
}