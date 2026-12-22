using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AiChatDesktop.Services;

/// <summary>
/// Загружает правила возможностей моделей из model-capabilities.json.
/// </summary>
public class ModelCapabilitiesService : IModelCapabilitiesService
{
	private const string CapabilitiesFileName = "model-capabilities.json";
	private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);

	private static readonly JsonSerializerOptions SerializerOptions = new()
	{
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		PropertyNameCaseInsensitive = true
	};

	private readonly ILogger<ModelCapabilitiesService> _logger;
	private readonly IReadOnlyList<Regex> _anthropicWebSearchRegexes;
	private readonly IReadOnlyList<Regex> _openAiResponsesWebSearchRegexes;
	private readonly IReadOnlyList<Regex> _openAiChatCompletionsWebSearchRegexes;

	public ModelCapabilitiesService(ILogger<ModelCapabilitiesService> logger)
	{
		_logger = logger;

		var capabilities = LoadCapabilities();
		_anthropicWebSearchRegexes = BuildRegexes(capabilities.AnthropicWebSearchPatterns);
		_openAiResponsesWebSearchRegexes = BuildRegexes(capabilities.OpenAiResponsesWebSearchPatterns);
		_openAiChatCompletionsWebSearchRegexes = BuildRegexes(capabilities.OpenAiChatCompletionsWebSearchPatterns);
	}

	/// <inheritdoc />
	public bool SupportsWebSearch(string? modelId)
	{
		if (string.IsNullOrWhiteSpace(modelId))
		{
			return false;
		}

		return MatchesAny(_anthropicWebSearchRegexes, modelId)
			|| MatchesAny(_openAiResponsesWebSearchRegexes, modelId)
			|| MatchesAny(_openAiChatCompletionsWebSearchRegexes, modelId);
	}

	/// <inheritdoc />
	public bool SupportsWebSearch(string? modelId, ProviderType provider, ApiSourceType apiSource)
	{
		if (string.IsNullOrWhiteSpace(modelId))
		{
			return false;
		}

		IReadOnlyList<Regex> patterns = provider switch
		{
			ProviderType.Anthropic => _anthropicWebSearchRegexes,
			ProviderType.OpenAiCompatible when apiSource == ApiSourceType.ProxyApi
				=> _openAiResponsesWebSearchRegexes,
			ProviderType.OpenAiCompatible => _openAiChatCompletionsWebSearchRegexes,
			_ => Array.Empty<Regex>()
		};

		return MatchesAny(patterns, modelId);
	}

	/// <inheritdoc />
	public bool IsAnthropicModel(string? modelId)
	{
		if (string.IsNullOrWhiteSpace(modelId))
		{
			return false;
		}

		var id = modelId.Trim();
		return id.Contains("claude", StringComparison.OrdinalIgnoreCase)
			|| id.StartsWith("anthropic/", StringComparison.OrdinalIgnoreCase);
	}

	private ModelCapabilities LoadCapabilities()
	{
		var path = Path.Combine(AppContext.BaseDirectory, CapabilitiesFileName);
		if (!File.Exists(path))
		{
			_logger.LogInformation(
				"Файл {File} не найден рядом с приложением. Используются правила по умолчанию.",
				CapabilitiesFileName);
			return ModelCapabilities.CreateDefault();
		}

		try
		{
			var json = File.ReadAllText(path);
			var parsed = JsonSerializer.Deserialize<ModelCapabilities>(json, SerializerOptions);

			if (parsed is null)
			{
				_logger.LogWarning("Файл {File} пуст. Используются правила по умолчанию.", CapabilitiesFileName);
				return ModelCapabilities.CreateDefault();
			}

			// Если новые поля отсутствуют, это старый формат файла. В этом случае
			// мигрируем legacy-правила. Если новые поля присутствуют, даже пустые
			// списки считаются явной настройкой пользователя и не заменяются defaults.
			if (!parsed.HasNewSchema)
			{
				var migrated = MigrateLegacyPatterns(parsed.LegacyWebSearchPatterns);
				if (migrated.HasAnyProviderPatterns)
				{
					_logger.LogInformation(
						"Старые правила webSearchPatterns из {File} автоматически распределены по API-маршрутам.",
						CapabilitiesFileName);
					return migrated;
				}

				if ((parsed.LegacyWebSearchPatterns?.Count ?? 0) > 0)
				{
					_logger.LogWarning(
						"В {File} не найдено распознаваемых legacy-правил веб-поиска. Используются правила по умолчанию.",
						CapabilitiesFileName);
				}
				else
				{
					_logger.LogInformation(
						"В {File} не задана схема возможностей. Используются правила по умолчанию.",
						CapabilitiesFileName);
				}

				return ModelCapabilities.CreateDefault();
			}

			if ((parsed.LegacyWebSearchPatterns?.Count ?? 0) > 0)
			{
				_logger.LogWarning(
					"Поле webSearchPatterns в {File} больше не используется. " +
					"Задайте правила отдельно для каждого API-маршрута.",
					CapabilitiesFileName);
			}

			return parsed;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
		{
			_logger.LogError(
				ex,
				"Не удалось прочитать {File}. Используются правила по умолчанию.",
				CapabilitiesFileName);
			return ModelCapabilities.CreateDefault();
		}
	}

	private ModelCapabilities MigrateLegacyPatterns(IEnumerable<string>? legacyPatterns)
	{
		var migrated = new ModelCapabilities
		{
			AnthropicWebSearchPatterns = new List<string>(),
			OpenAiResponsesWebSearchPatterns = new List<string>(),
			OpenAiChatCompletionsWebSearchPatterns = new List<string>()
		};
		if (legacyPatterns is null)
		{
			return migrated;
		}

		foreach (var rawPattern in legacyPatterns)
		{
			if (string.IsNullOrWhiteSpace(rawPattern))
			{
				continue;
			}

			var pattern = rawPattern.Trim();
			if (pattern.StartsWith("claude", StringComparison.OrdinalIgnoreCase)
				|| pattern.StartsWith("anthropic/", StringComparison.OrdinalIgnoreCase))
			{
				migrated.AnthropicWebSearchPatterns!.Add(pattern);
			}
			else if (pattern.StartsWith("gpt", StringComparison.OrdinalIgnoreCase)
					 || pattern.StartsWith("openai/", StringComparison.OrdinalIgnoreCase))
			{
				migrated.OpenAiResponsesWebSearchPatterns!.Add(pattern);
			}
			else if (pattern.StartsWith("deepseek", StringComparison.OrdinalIgnoreCase))
			{
				migrated.OpenAiChatCompletionsWebSearchPatterns!.Add(pattern);
			}
			else
			{
				_logger.LogWarning(
					"Не удалось безопасно перенести старый шаблон модели {Pattern}; он пропущен.",
					pattern);
			}
		}

		return migrated;
	}

	private IReadOnlyList<Regex> BuildRegexes(IEnumerable<string>? patterns)
	{
		var result = new List<Regex>();
		if (patterns is null)
		{
			return result;
		}

		foreach (var pattern in patterns)
		{
			if (string.IsNullOrWhiteSpace(pattern))
			{
				continue;
			}

			try
			{
				var escaped = Regex.Escape(pattern.Trim()).Replace("\\*", ".*");
				result.Add(new Regex(
					"^" + escaped + "$",
					RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
					RegexTimeout));
			}
			catch (ArgumentException ex)
			{
				_logger.LogWarning(ex, "Пропущен некорректный шаблон модели: {Pattern}", pattern);
			}
		}

		return result;
	}

	private static bool MatchesAny(IEnumerable<Regex> regexes, string modelId)
	{
		foreach (var candidate in GetIdCandidates(modelId))
		{
			foreach (var regex in regexes)
			{
				try
				{
					if (regex.IsMatch(candidate))
					{
						return true;
					}
				}
				catch (RegexMatchTimeoutException)
				{
					// Неподходящий/слишком сложный шаблон не должен ломать запуск чата.
				}
			}
		}

		return false;
	}

	private static IReadOnlyList<string> GetIdCandidates(string modelId)
	{
		var normalized = modelId.Trim();
		var candidates = new List<string> { normalized };

		var slashIndex = normalized.LastIndexOf('/');
		if (slashIndex >= 0 && slashIndex < normalized.Length - 1)
		{
			candidates.Add(normalized[(slashIndex + 1)..]);
		}

		return candidates;
	}
}