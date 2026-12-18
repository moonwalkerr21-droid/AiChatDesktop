using AiChatDesktop.Models.Enums;

namespace AiChatDesktop.Models;

/// <summary>
/// Настройки приложения.
/// </summary>
public class AppSettings
{
	/// <summary>
	/// Источник API.
	/// </summary>
	public ApiSourceType ApiSource
	{
		get;
		set;
	} = ApiSourceType.CustomApi;

	/// <summary>
	/// Формат API, используемый в режиме «Свой API». В режиме ProxyAPI игнорируется.
	/// </summary>
	public ProviderType CustomApiFormat
	{
		get;
		set;
	} = ProviderType.OpenAiCompatible;

	/// <summary>
	/// Базовый URL API-шлюза.
	/// </summary>
	public string BaseUrl
	{
		get;
		set;
	} = string.Empty;

	/// <summary>
	/// API-ключ.
	/// </summary>
	public string ApiKey
	{
		get;
		set;
	} = string.Empty;

	/// <summary>
	/// Системный промпт, передаваемый в каждом запросе.
	/// </summary>
	public string SystemPrompt
	{
		get;
		set;
	} = string.Empty;
}