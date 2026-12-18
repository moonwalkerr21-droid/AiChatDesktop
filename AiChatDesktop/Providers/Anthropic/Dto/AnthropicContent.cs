using AiChatDesktop.Models.Dto;
using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.Anthropic.Dto;

/// <summary>
/// Блок контента сообщения в формате Anthropic API.
/// </summary>
public class AnthropicContent
{
	[JsonPropertyName("type")]
	public string Type
	{
		get;
		set;
	} = "text";

	[JsonPropertyName("text")]
	public string Text
	{
		get;
		set;
	} = string.Empty;

	[JsonPropertyName("cache_control")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public CacheControl? CacheControl
	{
		get;
		set;
	}
}