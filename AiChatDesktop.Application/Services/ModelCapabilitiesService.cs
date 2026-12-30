using System.IO.Enumeration;
using System.Text.Json;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using Microsoft.Extensions.Logging;

namespace AiChatDesktop.Application.Services
{
	/// <summary>
	/// Определяет возможности моделей на основании конфигурации.
	/// </summary>
	public sealed class ModelCapabilitiesService : IModelCapabilitiesService
	{
		#region Data
		#region Fields
		private readonly ModelCapabilities _rules;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует сервис возможностей моделей.
		/// </summary>
		/// <param name="logger">Журнал событий.</param>
		public ModelCapabilitiesService(
			ILogger<ModelCapabilitiesService> logger
		)
		{
			var path = Path.Combine(
				AppContext.BaseDirectory,
				"model-capabilities.json");

			try
			{
				var options = new JsonSerializerOptions(
					JsonSerializerDefaults.Web)
				{
					AllowTrailingCommas = true,
					ReadCommentHandling = JsonCommentHandling.Skip
				};

				_rules = JsonSerializer.Deserialize<ModelCapabilities>(
					File.ReadAllText(path),
					options) ?? new();
			}
			catch (Exception ex) when (
				ex is IOException
				or UnauthorizedAccessException
				or JsonException)
			{
				logger.LogWarning(
					ex,
					"Не удалось прочитать {Path}. Vision отключён.",
					path);

				_rules = new();
			}

			_rules.ApplyDefaults();
		}
		#endregion

		#region Private
		/// <summary>
		/// Проверяет соответствие идентификатора модели заданным маскам.
		/// </summary>
		private static bool Matches(
			string[]? patterns,
			string id
		)
		{
			return patterns?.Any(pattern =>
			!string.IsNullOrWhiteSpace(pattern)
			&& FileSystemName.MatchesSimpleExpression(
				pattern.Trim(),
				id,
				ignoreCase: true)) == true;
		}
		#endregion

		#region IModelCapabilitiesService members
		/// <inheritdoc />
		public bool SupportsVision(
			string? modelId,
			ProviderType provider,
			ApiSourceType apiSource
		)
		{
			if (string.IsNullOrWhiteSpace(modelId))
			{
				return false;
			}

			var id = modelId.Trim();

			if (apiSource == ApiSourceType.ProxyApi
				&& !id.Contains('/'))
			{
				id = (provider == ProviderType.Anthropic
					? "anthropic/"
					: "openai/") + id;
			}

			var patterns = (apiSource, provider) switch
			{
				(ApiSourceType.ProxyApi, ProviderType.Anthropic) =>
					_rules.ProxyAnthropicVisionPatterns,

				(ApiSourceType.ProxyApi, ProviderType.OpenAiCompatible) =>
					_rules.ProxyOpenAiVisionPatterns,

				(ApiSourceType.CustomApi, ProviderType.Anthropic) =>
					_rules.CustomAnthropicVisionPatterns,

				(ApiSourceType.CustomApi, ProviderType.OpenAiCompatible) =>
					_rules.CustomOpenAiVisionPatterns,

				_ => null
			};

			return Matches(patterns, id);
		}

		/// <inheritdoc />
		public bool SupportsWebSearch(string? modelId)
		{
			return SupportsWebSearch(
				modelId,
				ProviderType.Anthropic,
				ApiSourceType.ProxyApi)
				|| SupportsWebSearch(
					modelId,
					ProviderType.OpenAiCompatible,
					ApiSourceType.ProxyApi)
				|| SupportsWebSearch(
					modelId,
					ProviderType.OpenAiCompatible,
					ApiSourceType.CustomApi);
		}

		/// <inheritdoc />
		public bool SupportsWebSearch(
			string? modelId,
			ProviderType provider,
			ApiSourceType apiSource
		)
		{
			if (string.IsNullOrWhiteSpace(modelId))
			{
				return false;
			}

			var patterns = provider switch
			{
				ProviderType.Anthropic =>
					_rules.AnthropicWebSearchPatterns,

				ProviderType.OpenAiCompatible
					when apiSource == ApiSourceType.ProxyApi =>
					_rules.OpenAiResponsesWebSearchPatterns,

				ProviderType.OpenAiCompatible =>
					_rules.OpenAiChatCompletionsWebSearchPatterns,

				_ => null
			};

			var id = modelId.Trim();

			var slash = id.LastIndexOf('/');

			return Matches(patterns, id)
				|| (slash >= 0
				&& Matches(patterns, id[(slash + 1)..]));
		}

		/// <inheritdoc />
		public bool IsAnthropicModel(string? modelId)
		{
			return !string.IsNullOrWhiteSpace(modelId)
				&& (modelId.Contains(
					"claude",
					StringComparison.OrdinalIgnoreCase)
				|| modelId.Trim().StartsWith(
					"anthropic/",
					StringComparison.OrdinalIgnoreCase));
		}
		#endregion
	}
}
