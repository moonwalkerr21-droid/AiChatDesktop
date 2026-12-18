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
}