using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.OpenAiCompatible.Dto;

/// <summary>
/// Сообщение в формате OpenAI API.
/// </summary>
public class OpenAiMessage
{
	[JsonPropertyName("role")]
	public string Role
	{
		get;
		set;
	} = "user";

	[JsonPropertyName("content")]
	public string Content
	{
		get;
		set;
	} = string.Empty;
}