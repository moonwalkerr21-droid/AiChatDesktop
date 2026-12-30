using System.Text.Json.Serialization;

namespace AiChatDesktop.Core.Models;

/// <summary>
/// Конфигурация возможностей моделей.
/// </summary>
public sealed class ModelCapabilities
{
	#region Properties
	public string[]? AnthropicWebSearchPatterns
	{
		get;
		set;
	}

	public string[]? OpenAiResponsesWebSearchPatterns
	{
		get;
		set;
	}

	public string[]? OpenAiChatCompletionsWebSearchPatterns
	{
		get;
		set;
	}

	public string[]? ProxyOpenAiVisionPatterns
	{
		get;
		set;
	}

	public string[]? ProxyAnthropicVisionPatterns
	{
		get;
		set;
	}

	public string[]? CustomOpenAiVisionPatterns
	{
		get;
		set;
	}

	public string[]? CustomAnthropicVisionPatterns
	{
		get;
		set;
	}

	/// <summary>
	/// Устаревший формат конфигурации веб-поиска.
	/// </summary>
	[JsonPropertyName("webSearchPatterns")]
	public string[]? LegacyWebSearchPatterns
	{
		get;
		set;
	}
	#endregion

	#region Internal
	/// <summary>
	/// Применяет настройки по умолчанию и переносит устаревшие правила.
	/// </summary>
	internal void ApplyDefaults()
	{
		if (AnthropicWebSearchPatterns != null
			|| OpenAiResponsesWebSearchPatterns != null
			|| OpenAiChatCompletionsWebSearchPatterns != null)
		{
			return;
		}

		string[] Select(params string[] prefixes)
		{
			return (LegacyWebSearchPatterns ?? [])
				.Where(pattern =>
					!string.IsNullOrWhiteSpace(pattern)
					&& prefixes.Any(prefix =>
						pattern.Trim().StartsWith(
							prefix,
							StringComparison.OrdinalIgnoreCase)))
				.ToArray();
		}

		AnthropicWebSearchPatterns = Select(
			"claude",
			"anthropic/");

		OpenAiResponsesWebSearchPatterns = Select(
			"gpt",
			"openai/");

		OpenAiChatCompletionsWebSearchPatterns = Select(
			"deepseek");

		if (AnthropicWebSearchPatterns.Length
			+ OpenAiResponsesWebSearchPatterns.Length
			+ OpenAiChatCompletionsWebSearchPatterns.Length == 0)
		{
			AnthropicWebSearchPatterns = ["claude-*"];

			OpenAiResponsesWebSearchPatterns = ["gpt-5*"];

			OpenAiChatCompletionsWebSearchPatterns =
			[
				"deepseek-v4-pro*",
				"deepseek-v4.1-flash*"
			];
		}
	}
	#endregion
}