using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.Anthropic.Dto;

/// <summary>
/// Управление кэшированием контента.
/// </summary>
public class CacheControl
{
	[JsonPropertyName("type")]
	public string Type
	{
		get;
		set;
	} = "ephemeral";
}