using AiChatDesktop.Models;
using AiChatDesktop.Models.Dto.Proxy;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Text.Json;

namespace AiChatDesktop.Services;

/// <summary>
/// Реализация <see cref="IProxyCatalogService"/>: загружает и парсит каталог моделей с ProxyAPI.
/// </summary>
public class ProxyCatalogService : IProxyCatalogService
{
	private readonly HttpClient _httpClient;
	private readonly ISettingsService _settingsService;
	private readonly ILogger<ProxyCatalogService> _logger;

	/// <summary>
	/// Создаёт сервис с зависимостями.
	/// </summary>
	public ProxyCatalogService(
		HttpClient httpClient,
		ISettingsService settingsService,
		ILogger<ProxyCatalogService> logger)
	{
		_httpClient = httpClient;
		_settingsService = settingsService;
		_logger = logger;
	}

	/// <inheritdoc />
	public async Task<IReadOnlyList<ProxyModelInfo>> GetCatalogAsync(CancellationToken cancellationToken)
	{
		var settings = _settingsService.Load();
		if (string.IsNullOrWhiteSpace(settings.ApiKey))
		{
			throw new ApiException("Не задан ApiKey для ProxyAPI. Укажите его в настройках.");
		}

		var url = ApiConstants.ProxyApiBaseUrl + ApiConstants.ProxyApiModelsPath;
		using var request = new HttpRequestMessage(HttpMethod.Get, url);
		request.Headers.Add(
			ApiConstants.AuthorizationHeader,
			ApiConstants.BearerPrefix + settings.ApiKey);

		using var response = await _httpClient
			.SendAsync(request, cancellationToken)
			.ConfigureAwait(false);

		if (!response.IsSuccessStatusCode)
		{
			var errorBody = await response.Content
				.ReadAsStringAsync(cancellationToken)
				.ConfigureAwait(false);
			_logger.LogError("Каталог моделей вернул {StatusCode}: {Body}", (int)response.StatusCode, errorBody);

			throw new ApiException(
				$"Не удалось получить каталог моделей: {(int)response.StatusCode} {errorBody}",
				(int)response.StatusCode);
		}

		var json = await response.Content
			.ReadAsStringAsync(cancellationToken)
			.ConfigureAwait(false);
		_logger.LogDebug("Ответ /v1/models: {Json}", json);

		return ParseCatalog(json);
	}

	private static IReadOnlyList<ProxyModelInfo> ParseCatalog(string json)
	{
		ProxyModelsResponse? parsed;
		try
		{
			parsed = JsonSerializer.Deserialize<ProxyModelsResponse>(json);
		}
		catch (JsonException ex)
		{
			var preview = json.Length > 500 ? json.Substring(0, 500) : json;
			throw new ApiException(
				$"Не удалось разобрать ответ каталога моделей: {ex.Message}. Ответ сервера: {preview}",
				ex);
		}

		if (parsed?.Data == null || parsed.Data.Count == 0)
		{
			var preview = json.Length > 500 ? json.Substring(0, 500) : json;
			throw new ApiException(
				$"Каталог моделей пуст. Проверьте ключ ProxyAPI или повторите позже. Ответ сервера: {preview}");
		}

		var result = new List<ProxyModelInfo>();
		foreach (var entry in parsed.Data)
		{
			if (string.IsNullOrWhiteSpace(entry.Id))
			{
				continue;
			}

			var provider = string.IsNullOrWhiteSpace(entry.OwnedBy) ? "other" : entry.OwnedBy!;
			var format = DetermineFormat(entry);

			result.Add(new ProxyModelInfo
			{
				CatalogId = entry.Id,
				DisplayName = entry.Id,
				Provider = provider,
				ApiFormat = format
			});
		}

		return result
			.OrderBy(m => m.Provider, StringComparer.OrdinalIgnoreCase)
			.ThenBy(m => m.CatalogId, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private static ProviderType DetermineFormat(ProxyModelEntry entry)
	{
		var ownedBy = entry.OwnedBy ?? string.Empty;
		var id = entry.Id;

		if (ownedBy.Contains("anthropic", StringComparison.OrdinalIgnoreCase) ||
			id.StartsWith("claude", StringComparison.OrdinalIgnoreCase) ||
			id.StartsWith("anthropic/", StringComparison.OrdinalIgnoreCase))
		{
			return ProviderType.Anthropic;
		}

		return ProviderType.OpenAiCompatible;
	}
}