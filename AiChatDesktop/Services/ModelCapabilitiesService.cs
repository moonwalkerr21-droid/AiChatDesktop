using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using AiChatDesktop.Models;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace AiChatDesktop.Services;

/// <summary>
/// Реализация <see cref="IModelCapabilitiesService"/>.
/// </summary>
public class ModelCapabilitiesService : IModelCapabilitiesService
{
	private const string CapabilitiesFileName = "model-capabilities.json";

	private static readonly JsonSerializerOptions SerializerOptions = new()
	{
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		PropertyNameCaseInsensitive = true
	};

	private readonly ILogger<ModelCapabilitiesService> _logger;
	private readonly string _capabilitiesPath;

	private readonly ModelCapabilities _capabilities;
	private readonly List<Regex> _webSearchRegexes;

	/// <summary>
	/// Создаёт сервис и читает конфиг (или использует значения по умолчанию).
	/// </summary>
	public ModelCapabilitiesService(ILogger<ModelCapabilitiesService> logger)
	{
		_logger = logger;
		_capabilitiesPath = Path.Combine(AppContext.BaseDirectory, CapabilitiesFileName);
		_capabilities = LoadCapabilities();
		_webSearchRegexes = BuildRegexes(_capabilities.WebSearchPatterns);
	}

	/// <inheritdoc />
	public bool SupportsWebSearch(string? modelId)
	{
		if (string.IsNullOrWhiteSpace(modelId))
		{
			return false;
		}

		var candidates = GetIdCandidates(modelId);

		foreach (var regex in _webSearchRegexes)
		{
			foreach (var candidate in candidates)
			{
				if (regex.IsMatch(candidate))
				{
					return true;
				}
			}
		}

		return false;
	}

	/// <inheritdoc />
	public bool IsAnthropicModel(string? modelId)
	{
		if (string.IsNullOrWhiteSpace(modelId))
		{
			return false;
		}

		var id = modelId.ToLowerInvariant();
		return id.Contains("claude") || id.StartsWith("anthropic/");
	}

	private ModelCapabilities LoadCapabilities()
	{
		if (!File.Exists(_capabilitiesPath))
		{
			_logger.LogInformation(
				"Файл {File} не найден рядом с приложением. Используются паттерны по умолчанию.",
				CapabilitiesFileName);
			return ModelCapabilities.CreateDefault();
		}

		try
		{
			var json = File.ReadAllText(_capabilitiesPath);
			var parsed = JsonSerializer.Deserialize<ModelCapabilities>(json, SerializerOptions);

			if (parsed == null
				|| parsed.WebSearchPatterns == null
				|| parsed.WebSearchPatterns.Count == 0)
			{
				_logger.LogWarning(
					"Файл {File} пуст или не содержит webSearchPatterns. Используются паттерны по умолчанию.",
					CapabilitiesFileName);
				return ModelCapabilities.CreateDefault();
			}

			return parsed;
		}
		catch (Exception ex)
		{
			_logger.LogError(
				ex,
				"Не удалось прочитать {File}. Используются паттерны по умолчанию.",
				CapabilitiesFileName);
			return ModelCapabilities.CreateDefault();
		}
	}

	private static List<Regex> BuildRegexes(IEnumerable<string> patterns)
	{
		var result = new List<Regex>();

		foreach (var pattern in patterns)
		{
			if (string.IsNullOrWhiteSpace(pattern))
			{
				continue;
			}

			var escaped = Regex.Escape(pattern).Replace("\\*", ".*");
			result.Add(new Regex(
				"^" + escaped + "$",
				RegexOptions.IgnoreCase | RegexOptions.Compiled));
		}

		return result;
	}

	private static List<string> GetIdCandidates(string modelId)
	{
		var candidates = new List<string> { modelId };

		int slashIndex = modelId.IndexOf('/');
		if (slashIndex > 0 && slashIndex < modelId.Length - 1)
		{
			candidates.Add(modelId.Substring(slashIndex + 1));
		}

		return candidates;
	}
}