using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.OpenAiCompatible.Dto;

/// <summary>
/// Тело запроса к OpenAI-совместимому API.
/// </summary>
public class OpenAiRequest
{
	[JsonPropertyName("model")]
	public string Model
	{
		get;
		set;
	} = string.Empty;

	[JsonPropertyName("messages")]
	public List<OpenAiMessage> Messages
	{
		get;
		set;
	} = new();

	[JsonPropertyName("stream")]
	public bool Stream
	{
		get;
		set;
	} = true;

	/// <summary>
	/// Инструменты, доступные модели.
	/// </summary>
	[JsonPropertyName("tools")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public List<OpenAiTool>? Tools
	{
		get;
		set;
	}
}

/// <summary>
/// Инструмент OpenAI-совместимого API.
/// </summary>
public class OpenAiTool
{
	/// <summary>
	/// Тип инструмента.
	/// </summary>
	[JsonPropertyName("type")]
	public string Type
	{
		get;
		set;
	} = "deepseek_web_search";

	/// <summary>
	/// Имя инструмента.
	/// </summary>
	[JsonPropertyName("name")]
	public string Name
	{
		get;
		set;
	} = "deepseek_web_search";
}