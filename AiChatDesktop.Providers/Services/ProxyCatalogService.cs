using System.Text.Json;
using AiChatDesktop.Application.Services;
using AiChatDesktop.Core.Common;
using AiChatDesktop.Core.Dto;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Providers.Networking;
using Microsoft.Extensions.Logging;

namespace AiChatDesktop.Providers.Services
{
	/// <summary>
	/// Реализация <see cref="IProxyCatalogService" />.
	/// </summary>
	public class ProxyCatalogService : IProxyCatalogService
	{
		#region Data
		#region Fields
		/// <summary>
		/// Стоп-слова в идентификаторе модели для отсеивания не-чатовых моделей.
		/// </summary>
		private static readonly string[] _nonChatKeywords =
		{
			"embed",
			"embedding",
			"tts",
			"whisper",
			"transcribe",
			"audio",
			"speech",
			"asr",
			"voice",
			"image",
			"video",
			"vision-exp",
			"guard",
			"safeguard",
			"moderation"
		};

		private readonly HttpClient _httpClient;

		private readonly ISettingsService _settingsService;

		private readonly ILogger<ProxyCatalogService> _logger;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует экземпляр типа <see cref="ProxyCatalogService" />.
		/// </summary>
		/// <param name="httpClient">HTTP клиент.</param>
		/// <param name="settingsService">Сервис настроек.</param>
		/// <param name="logger">Логгер.</param>
		public ProxyCatalogService(
			HttpClient httpClient,
			ISettingsService settingsService,
			ILogger<ProxyCatalogService> logger
		)
		{
			_httpClient = httpClient
				?? throw new ArgumentNullException(nameof(httpClient));
			_settingsService = settingsService
				?? throw new ArgumentNullException(nameof(settingsService));
			_logger = logger
				?? throw new ArgumentNullException(nameof(logger));
		}
		#endregion

		#region Private
		/// <summary>
		/// Парсит JSON-ответ каталога, фильтрует модели и определяет формат API.
		/// </summary>
		private static IReadOnlyList<ProxyModelInfo> ParseCatalog(string json)
		{
			ProxyModelsResponse? parsed;

			try
			{
				parsed = JsonSerializer.Deserialize<ProxyModelsResponse>(json);
			}
			catch (JsonException ex)
			{
				var preview = json.Length > 500
					? json.Substring(0, 500)
					: json;

				throw new ApiException(
					$"Не удалось разобрать ответ каталога моделей: {ex.Message}. Ответ сервера: {preview}",
					ex);
			}

			if (parsed?.Data == null || parsed.Data.Count == 0)
			{
				var preview = json.Length > 500
					? json.Substring(0, 500)
					: json;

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

				if (!ProxyApiModelSupport.IsSupportedVendor(entry.OwnedBy))
				{
					continue;
				}

				if (!IsChatModel(entry.Id))
				{
					continue;
				}

				var provider = entry.OwnedBy!.Trim();
				var format = DetermineFormat(entry);

				result.Add(new ProxyModelInfo
					{
						CatalogId = entry.Id,
						DisplayName = entry.Id,
						Provider = provider,
						ApiFormat = format
					});
			}

			if (result.Count == 0)
			{
				throw new ApiException(
					"Каталог ProxyAPI не содержит поддерживаемых моделей. Проверьте доступность моделей для вашего API-ключа.");
			}

			return result.OrderBy(model => model.Provider, StringComparer.OrdinalIgnoreCase)
				.ThenBy(model => model.CatalogId, StringComparer.OrdinalIgnoreCase)
				.ToList();
		}

		/// <summary>
		/// Проверяет, является ли модель чатовой.
		/// </summary>
		private static bool IsChatModel(string id)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				return false;
			}

			var lower = id.ToLowerInvariant();

			foreach (var keyword in _nonChatKeywords)
			{
				if (lower.Contains(keyword))
				{
					return false;
				}
			}

			return true;
		}

		/// <summary>
		/// Определяет формат API для модели.
		/// </summary>
		private static ProviderType DetermineFormat(ProxyModelEntry entry)
		{
			var ownedBy = entry.OwnedBy ?? string.Empty;
			var id = entry.Id;

			if (ownedBy.Contains("anthropic", StringComparison.OrdinalIgnoreCase)
				|| id.StartsWith("claude", StringComparison.OrdinalIgnoreCase)
				|| id.StartsWith("anthropic/", StringComparison.OrdinalIgnoreCase))
			{
				return ProviderType.Anthropic;
			}

			return ProviderType.OpenAiCompatible;
		}
		#endregion

		#region IProxyCatalogService members
		/// <inheritdoc />
		public async Task<IReadOnlyList<ProxyModelInfo>> GetCatalogAsync(
			Guid profileId,
			CancellationToken cancellationToken
		)
		{
			var settings = _settingsService.LoadProfile(profileId);

			if (settings.ApiSource != ApiSourceType.ProxyApi)
			{
				throw new ApiException("Каталог доступен только для профилей ProxyAPI.");
			}

			if (string.IsNullOrWhiteSpace(settings.ApiKey))
			{
				throw new ApiException("Не задан ApiKey для ProxyAPI. Укажите его в настройках.");
			}

			var url = ApiConstants.ProxyApiBaseUrl + ApiConstants.ProxyApiModelsPath;

			using (var request = new HttpRequestMessage(HttpMethod.Get, url))
			{
				request.Headers.Add(ApiConstants.AuthorizationHeader, ApiConstants.BearerPrefix + settings.ApiKey);

				using (var response = await _httpClient.SendAsync(request, cancellationToken)
					.ConfigureAwait(false))
				{
					if (!response.IsSuccessStatusCode)
					{
						var errorPreview = await HttpContentPreviewReader.ReadPreviewAsync(
							response.Content,
							cancellationToken)
							.ConfigureAwait(false);

						_logger.LogError(
							"Каталог моделей ProxyAPI вернул HTTP {StatusCode}. Тело ответа не записывается в лог.",
							(int)response.StatusCode);

						throw new ApiException(
							$"Не удалось получить каталог моделей: {(int)response.StatusCode} {errorPreview}",
							(int)response.StatusCode);
					}

					var json = await response.Content.ReadAsStringAsync(cancellationToken)
						.ConfigureAwait(false);

					var models = ParseCatalog(json);

					_logger.LogDebug("Каталог ProxyAPI загружен: {ModelCount} поддерживаемых моделей.", models.Count);

					return models;
				}
			}
		}
		#endregion
	}
}
