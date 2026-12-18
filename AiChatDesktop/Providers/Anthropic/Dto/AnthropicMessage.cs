using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.Anthropic.Dto;

/// <summary>
/// Сообщение в формате Anthropic Messages API.
/// </summary>
public class AnthropicMessage
{
	[JsonPropertyName("role")]
	public string Role
	{
		get;
		set;
	} = "user";

	[JsonPropertyName("content")]
	public List<AnthropicContent> Content
	{
		get;
		set;
	} = new();
}