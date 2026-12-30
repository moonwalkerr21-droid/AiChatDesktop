using System.Text.Json.Serialization;

namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Конфигурация возможностей моделей.
	/// </summary>
	public sealed class ModelCapabilities
	{
		#region Properties
		/// <summary>
		/// Задаёт шаблоны моделей с веб-поиском через Anthropic.
		/// </summary>
		public string[]? AnthropicWebSearchPatterns
		{
			get;
			set;
		}

		/// <summary>
		/// Задаёт шаблоны моделей с веб-поиском через Responses API.
		/// </summary>
		public string[]? OpenAiResponsesWebSearchPatterns
		{
			get;
			set;
		}

		/// <summary>
		/// Задаёт шаблоны моделей с веб-поиском через Chat Completions.
		/// </summary>
		public string[]? OpenAiChatCompletionsWebSearchPatterns
		{
			get;
			set;
		}

		/// <summary>
		/// Задаёт шаблоны моделей с поддержкой изображений для OpenAI через ProxyAPI.
		/// </summary>
		public string[]? ProxyOpenAiVisionPatterns
		{
			get;
			set;
		}

		/// <summary>
		/// Задаёт шаблоны моделей с поддержкой изображений для Anthropic через ProxyAPI.
		/// </summary>
		public string[]? ProxyAnthropicVisionPatterns
		{
			get;
			set;
		}

		/// <summary>
		/// Задаёт шаблоны моделей с поддержкой изображений для собственного OpenAI-совместимого API.
		/// </summary>
		public string[]? CustomOpenAiVisionPatterns
		{
			get;
			set;
		}

		/// <summary>
		/// Задаёт шаблоны моделей с поддержкой изображений для собственного API Anthropic.
		/// </summary>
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

		/// <summary>
		/// Модели с доступной пробной отправкой изображений без гарантии поддержки API.
		/// </summary>
		public string[]? TrialVisionPatterns
		{
			get;
			set;
		}
		#endregion

		#region Public
		/// <summary>
		/// Применяет настройки по умолчанию и переносит устаревшие правила.
		/// </summary>
		/// <param name="defaults">Встроенные правила для отсутствующих разделов.</param>
		internal void ApplyDefaults(ModelCapabilities defaults)
		{
			if (LegacyWebSearchPatterns != null
				&& AnthropicWebSearchPatterns == null
				&& OpenAiResponsesWebSearchPatterns == null
				&& OpenAiChatCompletionsWebSearchPatterns == null)
			{
				AnthropicWebSearchPatterns = SelectLegacy("claude", "anthropic/");
				OpenAiResponsesWebSearchPatterns = SelectLegacy("gpt", "openai/");
				OpenAiChatCompletionsWebSearchPatterns = SelectLegacy("deepseek");
			}

			AnthropicWebSearchPatterns ??= defaults.AnthropicWebSearchPatterns;
			OpenAiResponsesWebSearchPatterns ??= defaults.OpenAiResponsesWebSearchPatterns;
			OpenAiChatCompletionsWebSearchPatterns ??= defaults.OpenAiChatCompletionsWebSearchPatterns;
			ProxyOpenAiVisionPatterns ??= defaults.ProxyOpenAiVisionPatterns;
			ProxyAnthropicVisionPatterns ??= defaults.ProxyAnthropicVisionPatterns;
			CustomOpenAiVisionPatterns ??= defaults.CustomOpenAiVisionPatterns;
			CustomAnthropicVisionPatterns ??= defaults.CustomAnthropicVisionPatterns;
			TrialVisionPatterns ??= defaults.TrialVisionPatterns;
		}
		#endregion

		#region Private
		private string[] SelectLegacy(params string[] prefixes)
		{
			return (LegacyWebSearchPatterns ?? [])
				.Where(pattern => !string.IsNullOrWhiteSpace(pattern)
					&& prefixes.Any(prefix => pattern.Trim().StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
				.ToArray();
		}
		#endregion
	}
}
