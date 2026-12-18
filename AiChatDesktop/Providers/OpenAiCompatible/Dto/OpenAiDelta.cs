using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.OpenAiCompatible.Dto;

/// <summary>
/// Дельта (фрагмент) ответа в потоке OpenAI API.
/// </summary>
public class OpenAiDelta
{
	[JsonPropertyName("content")]
	public string? Content
	{
		get;
		set;
	}

	/// <summary>
	/// Размышления модели.
	/// </summary>
	[JsonPropertyName("reasoning_content")]
	public string? ReasoningContent
	{
		get;
		set;
	}

	/// <summary>
	/// Размышления модели.
	/// </summary>
	[JsonPropertyName("reasoning")]
	public string? Reasoning
	{
		get;
		set;
	}

	[JsonPropertyName("role")]
	public string? Role
	{
		get;
		set;
	}
}