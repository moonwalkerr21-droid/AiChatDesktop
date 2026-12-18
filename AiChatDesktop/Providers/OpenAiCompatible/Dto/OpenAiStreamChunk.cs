using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.OpenAiCompatible.Dto;

/// <summary>
/// Чанк потокового ответа от OpenAI-совместимого API.
/// </summary>
public class OpenAiStreamChunk
{
	[JsonPropertyName("id")]
	public string Id
	{
		get;
		set;
	} = string.Empty;

	[JsonPropertyName("choices")]
	public List<OpenAiChoice> Choices
	{
		get;
		set;
	} = new();
}

/// <summary>
/// Вариант ответа в чанке OpenAI API.
/// </summary>
public class OpenAiChoice
{
	[JsonPropertyName("delta")]
	public OpenAiDelta Delta
	{
		get;
		set;
	} = new();

	[JsonPropertyName("finish_reason")]
	public string? FinishReason
	{
		get;
		set;
	}
}