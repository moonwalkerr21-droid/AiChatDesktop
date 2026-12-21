using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers.Anthropic.Dto;

/// <summary>
/// Тело запроса к Anthropic Messages API.
/// </summary>
public class AnthropicRequest
{
	[JsonPropertyName("model")]
	public string Model
	{
		get;
		set;
	} = string.Empty;

	[JsonPropertyName("max_tokens")]
	public int MaxTokens
	{
		get;
		set;
	} = 8192;

	[JsonPropertyName("system")]
	public string? System
	{
		get;
		set;
	}

	[JsonPropertyName("messages")]
	public List<AnthropicMessage> Messages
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

	[JsonPropertyName("thinking")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public AnthropicThinking? Thinking
	{
		get;
		set;
	}

	[JsonPropertyName("output_config")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public AnthropicOutputConfig? OutputConfig
	{
		get;
		set;
	}

	[JsonPropertyName("reasoning_effort")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public string? ReasoningEffort
	{
		get;
		set;
	}

	/// <summary>
	/// Инструменты, доступные модели.
	/// </summary>
	[JsonPropertyName("tools")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public List<AnthropicTool>? Tools
	{
		get;
		set;
	}
}

/// <summary>
/// Конфигурация расширенного или адаптивного мышления.
/// </summary>
public class AnthropicThinking
{
	[JsonPropertyName("type")]
	public string Type
	{
		get;
		set;
	} = "enabled";

	[JsonPropertyName("budget_tokens")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public int BudgetTokens
	{
		get;
		set;
	} = 4096;

	[JsonPropertyName("display")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public string? Display
	{
		get;
		set;
	}
}

/// <summary>
/// Конфигурация вывода для адаптивного мышления.
/// </summary>
public class AnthropicOutputConfig
{
	[JsonPropertyName("effort")]
	public string Effort
	{
		get;
		set;
	} = "medium";
}

/// <summary>
/// Инструмент Anthropic API.
/// </summary>
public class AnthropicTool
{
	/// <summary>
	/// Тип инструмента.
	/// </summary>
	[JsonPropertyName("type")]
	public string Type
	{
		get;
		set;
	} = "web_search_20250305";

	/// <summary>
	/// Имя инструмента.
	/// </summary>
	[JsonPropertyName("name")]
	public string Name
	{
		get;
		set;
	} = "web_search";

	/// <summary>
	/// Максимальное число поисковых запросов за один ответ.
	/// </summary>
	[JsonPropertyName("max_uses")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public int? MaxUses
	{
		get;
		set;
	}
}