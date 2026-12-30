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
			ArgumentNullException.ThrowIfNull(logger);

			var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
			{
				AllowTrailingCommas = true,
				ReadCommentHandling = JsonCommentHandling.Skip
			};

			var defaults = LoadDefaults(options);
			var path = Path.Combine(AppContext.BaseDirectory, "model-capabilities.json");

			try
			{
				_rules = JsonSerializer.Deserialize<ModelCapabilities>(File.ReadAllText(path), options)
					?? throw new JsonException("Пустая конфигурация возможностей моделей.");

				_rules.ApplyDefaults(defaults);
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
			{
				logger.LogWarning(ex, "Не удалось прочитать {Path}. Применены встроенные правила.", path);
				_rules = defaults;
			}
		}
		#endregion

		#region Private
		private static ModelCapabilities LoadDefaults(JsonSerializerOptions options)
		{
			var assembly = typeof(ModelCapabilitiesService).Assembly;

			using (var stream = assembly.GetManifestResourceStream("AiChatDesktop.DefaultCapabilities.json"))
			{
				return JsonSerializer.Deserialize<ModelCapabilities>(
					stream ?? throw new InvalidOperationException("Не найдены встроенные правила."),
					options) ?? throw new InvalidOperationException("Встроенные правила пусты.");
			}
		}

		private static bool Matches(
			string[]? patterns,
			string id,
			string vendor
		)
		{
			var prefix = vendor + "/";
			var shortId = id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
				? id[prefix.Length..]
				: id;
			var fullId = id.Contains('/') ? id : prefix + id;

			foreach (var pattern in patterns ?? [])
			{
				if (string.IsNullOrWhiteSpace(pattern))
				{
					continue;
				}

				var rule = pattern.Trim();
				var candidate = rule.Contains('/') ? fullId : shortId;

				if (FileSystemName.MatchesSimpleExpression(rule, candidate, ignoreCase: true))
				{
					return true;
				}
			}

			return false;
		}

		private static bool IsDeepSeek(
			string id,
			AppSettings settings
		)
		{
			return id.StartsWith("deepseek/", StringComparison.OrdinalIgnoreCase)
				|| id.StartsWith("deepseek-", StringComparison.OrdinalIgnoreCase)
				|| (settings.ApiSource == ApiSourceType.CustomApi
					&& Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var address)
					&& address.Host.Equals("api.deepseek.com", StringComparison.OrdinalIgnoreCase));
		}

		private bool MatchesVision(
			string id,
			string vendor,
			ProviderType provider,
			ApiSourceType source
		)
		{
			var patterns = (source, provider) switch
			{
				(ApiSourceType.ProxyApi, ProviderType.Anthropic) => _rules.ProxyAnthropicVisionPatterns,
				(ApiSourceType.ProxyApi, ProviderType.OpenAiCompatible) => _rules.ProxyOpenAiVisionPatterns,
				(ApiSourceType.CustomApi, ProviderType.Anthropic) => _rules.CustomAnthropicVisionPatterns,
				(ApiSourceType.CustomApi, ProviderType.OpenAiCompatible) => _rules.CustomOpenAiVisionPatterns,
				_ => null
			};

			return Matches(patterns, id, vendor);
		}

		private WebSearchRoute GetSearchRoute(
			string id,
			string vendor,
			ApiSourceType source
		)
		{
			return vendor switch
			{
				"anthropic" => WebSearchRoute.Anthropic,
				"deepseek" when source == ApiSourceType.CustomApi =>
					Matches(_rules.OpenAiResponsesWebSearchPatterns, id, vendor)
						? WebSearchRoute.Responses
						: WebSearchRoute.DeepSeek,
				"openai" => WebSearchRoute.Responses,
				_ => WebSearchRoute.None
			};
		}

		private ModelAccess ResolveAccess(
			string id,
			string vendor,
			ProviderType provider,
			AppSettings settings
		)
		{
			var vision = MatchesVision(id, vendor, provider, settings.ApiSource);
			var trial = !vision && (settings.AllowUnlistedVision
				|| (vendor == "openai" && Matches(_rules.TrialVisionPatterns, id, vendor)));

			var route = GetSearchRoute(id, vendor, settings.ApiSource);
			var patterns = route switch
			{
				WebSearchRoute.Anthropic => _rules.AnthropicWebSearchPatterns,
				WebSearchRoute.Responses => _rules.OpenAiResponsesWebSearchPatterns,
				WebSearchRoute.DeepSeek => _rules.OpenAiChatCompletionsWebSearchPatterns,
				_ => null
			};

			var search = Matches(patterns, id, vendor);
			var manual = !search && route != WebSearchRoute.None && settings.AllowUnlistedWebSearch;

			return new ModelAccess(
				vision || trial,
				trial,
				search || manual ? route : WebSearchRoute.None,
				manual);
		}
		#endregion

		#region IModelCapabilitiesService members
		/// <inheritdoc />
		public ModelAccess Resolve(
			string? modelId,
			ProviderType provider,
			AppSettings settings
		)
		{
			ArgumentNullException.ThrowIfNull(settings);

			if (string.IsNullOrWhiteSpace(modelId)
				|| (settings.ApiSource == ApiSourceType.CustomApi && settings.CustomApiFormat != provider))
			{
				return default;
			}

			var id = modelId.Trim();

			if (settings.ApiSource == ApiSourceType.ProxyApi
				&& !ProxyApiModelSupport.TryValidateModel(id, provider, out _))
			{
				return default;
			}

			var vendor = provider == ProviderType.Anthropic
				? "anthropic"
				: IsDeepSeek(id, settings) ? "deepseek" : "openai";

			return ResolveAccess(id, vendor, provider, settings);
		}

		/// <inheritdoc />
		public bool SupportsVision(
			string? modelId,
			ProviderType provider,
			ApiSourceType apiSource
		)
		{
			return Resolve(modelId, provider, new AppSettings
			{
				ApiSource = apiSource,
				CustomApiFormat = provider
			}).CanSendImages;
		}

		/// <inheritdoc />
		public bool SupportsWebSearch(string? modelId)
		{
			var provider = IsAnthropicModel(modelId)
				? ProviderType.Anthropic
				: ProviderType.OpenAiCompatible;

			return SupportsWebSearch(modelId, provider, ApiSourceType.ProxyApi)
				|| SupportsWebSearch(modelId, provider, ApiSourceType.CustomApi);
		}

		/// <inheritdoc />
		public bool SupportsWebSearch(
			string? modelId,
			ProviderType provider,
			ApiSourceType apiSource
		)
		{
			return Resolve(modelId, provider, new AppSettings
			{
				ApiSource = apiSource,
				CustomApiFormat = provider
			}).CanSearch;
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
