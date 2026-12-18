using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.Proxy;

/// <summary>
/// Ответ каталога моделей от ProxyAPI на запрос моделей из каталога.
/// </summary>
public class ProxyModelsResponse
{
	/// <summary>
	/// Массив описаний моделей.
	/// </summary>
	[JsonPropertyName("data")]
	public List<ProxyModelEntry>? Data
	{
		get;
		set;
	}
}

/// <summary>
/// Одна запись модели из каталога ProxyAPI.
/// </summary>
public class ProxyModelEntry
{
	/// <summary>
	/// Идентификатор модели.
	/// </summary>
	[JsonPropertyName("id")]
	public string Id
	{
		get;
		set;
	} = string.Empty;

	/// <summary>
	/// Вендор-владелец модели.
	/// </summary>
	[JsonPropertyName("owned_by")]
	public string? OwnedBy
	{
		get;
		set;
	}
}