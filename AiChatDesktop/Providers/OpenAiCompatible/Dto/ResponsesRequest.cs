using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.OpenAiCompatible.Dto;

/// <summary>
/// Тело запроса к OpenAI Responses API.
/// </summary>
public class ResponsesRequest
{
	[JsonPropertyName("model")]
	public string Model
	{
		get;
		set;
	} = string.Empty;

	/// <summary>
	/// Системная инструкция.
	/// </summary>
	[JsonPropertyName("instructions")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public string? Instructions
	{
		get;
		set;
	}

	/// <summary>
	/// История диалога.
	/// </summary>
	[JsonPropertyName("input")]
	public List<ResponsesInputMessage> Input
	{
		get;
		set;
	} = new();

	/// <summary>
	/// Инструменты.
	/// </summary>
	[JsonPropertyName("tools")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public List<ResponsesTool>? Tools
	{
		get;
		set;
	}

	[JsonPropertyName("stream")]
	public bool Stream
	{
		get;
		set;
	} = true;

	[JsonPropertyName("max_output_tokens")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public int? MaxOutputTokens
	{
		get;
		set;
	}
}

/// <summary>
/// Сообщение в поле input Responses API.
/// </summary>
public class ResponsesInputMessage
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

/// <summary>
/// Инструмент Responses API.
/// </summary>
public class ResponsesTool
{
	[JsonPropertyName("type")]
	public string Type
	{
		get;
		set;
	} = "web_search";
}