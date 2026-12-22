using System.Text.Json.Serialization;

namespace AiChatDesktop.Models;

/// <summary>
/// Описания возможностей моделей, настраиваемые через model-capabilities.json.
/// Возможности разделены по API-формату и маршруту запроса, поскольку один и тот же
/// model id не гарантирует одинаковую поддержку инструментов у разных шлюзов.
/// </summary>
public class ModelCapabilities
{
	[JsonPropertyName("anthropicWebSearchPatterns")]
	public List<string>? AnthropicWebSearchPatterns { get; set; }

	[JsonPropertyName("openAiResponsesWebSearchPatterns")]
	public List<string>? OpenAiResponsesWebSearchPatterns { get; set; }

	[JsonPropertyName("openAiChatCompletionsWebSearchPatterns")]
	public List<string>? OpenAiChatCompletionsWebSearchPatterns { get; set; }

	/// <summary>
	/// Старое общее поле оставлено только для обнаружения устаревшей конфигурации.
	/// Оно не используется для принятия решения, так как не указывает формат API.
	/// </summary>
	[JsonPropertyName("webSearchPatterns")]
	public List<string>? LegacyWebSearchPatterns { get; set; }

	/// <summary>
	/// Набор значений по умолчанию для актуальной схемы.
	/// </summary>
	public static ModelCapabilities CreateDefault()
	{
		return new ModelCapabilities
		{
			AnthropicWebSearchPatterns = new List<string>
			{
				"claude-*"
			},
			OpenAiResponsesWebSearchPatterns = new List<string>
			{
				"gpt-5*"
			},
			OpenAiChatCompletionsWebSearchPatterns = new List<string>
			{
				"deepseek-v4-pro*",
				"deepseek-v4.1-flash*"
			}
		};
	}

	/// <summary>
	/// Позволяет отличить новую схему с явно пустыми списками от старого файла,
	/// в котором новые поля отсутствуют.
	/// </summary>
	public bool HasNewSchema =>
		AnthropicWebSearchPatterns is not null
		|| OpenAiResponsesWebSearchPatterns is not null
		|| OpenAiChatCompletionsWebSearchPatterns is not null;

	public bool HasAnyProviderPatterns =>
		(AnthropicWebSearchPatterns?.Count ?? 0) > 0
		|| (OpenAiResponsesWebSearchPatterns?.Count ?? 0) > 0
		|| (OpenAiChatCompletionsWebSearchPatterns?.Count ?? 0) > 0;
}