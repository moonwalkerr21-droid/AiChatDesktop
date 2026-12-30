using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using AiChatDesktop.Core.Dto;
using AiChatDesktop.Core.Interfaces.Updates;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Updates.Infrastructure;
using Microsoft.Extensions.Logging;

namespace AiChatDesktop.Updates.Services
{
	/// <summary>
	/// Получает информацию о последних стабильных релизах GitHub.
	/// </summary>
	public sealed class GitHubUpdateService : IGitHubUpdateService
	{
		#region Data
		#region Consts
		private const string ReleasesLatestPath =
			$"https://api.github.com/repos/{UpdateConstants.Owner}/{UpdateConstants.Repository}/releases/latest";
		#endregion

		#region Fields
		private static readonly JsonSerializerOptions _serializerOptions = new()
		{
			PropertyNameCaseInsensitive = true
		};

		private readonly HttpClient _httpClient;

		private readonly ILogger<GitHubUpdateService> _logger;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует сервис получения релизов GitHub.
		/// </summary>
		/// <param name="httpClient">HTTP-клиент.</param>
		/// <param name="logger">Журнал событий.</param>
		public GitHubUpdateService(
			HttpClient httpClient,
			ILogger<GitHubUpdateService> logger
		)
		{
			_httpClient = httpClient
				?? throw new ArgumentNullException(nameof(httpClient));
			_logger = logger
				?? throw new ArgumentNullException(nameof(logger));
		}
		#endregion

		#region Private
		/// <summary>
		/// Проверяет, подходит ли файл релиза для автоматической установки.
		/// </summary>
		private static bool IsValidUpdateAsset(GitHubAsset asset)
		{
			return UpdateConstants.IsSafeAssetName(asset.Name)
				&& asset.Name!.StartsWith(
					"AiChatDesktop-v",
					StringComparison.OrdinalIgnoreCase)
				&& asset.Name.EndsWith(
					".zip",
					StringComparison.OrdinalIgnoreCase)
				&& !string.IsNullOrWhiteSpace(asset.BrowserDownloadUrl)
				&& UpdateConstants.IsTrustedDownloadUrl(asset.BrowserDownloadUrl)
				&& UpdateConstants.HasValidSha256Digest(asset.Digest)
				&& asset.Size > 0
				&& asset.Size <= UpdateConstants.MaxUpdateArchiveBytes;
		}
		#endregion

		#region IGitHubUpdateService members
		/// <inheritdoc />
		public async Task<UpdateInfo?> CheckForUpdatesAsync(
			CancellationToken cancellationToken
		)
		{
			using (var request = new HttpRequestMessage(
				HttpMethod.Get,
				ReleasesLatestPath))
			{
				request.Headers.UserAgent.ParseAdd("AiChatDesktop");

				using (var response = await _httpClient.SendAsync(
					request,
					HttpCompletionOption.ResponseHeadersRead,
					cancellationToken)
					.ConfigureAwait(false))
				{
					if (!response.IsSuccessStatusCode)
					{
						_logger.LogWarning(
							"GitHub Releases вернул HTTP {StatusCode} при проверке обновлений.",
							(int)response.StatusCode);

						response.EnsureSuccessStatusCode();
					}

					await using (var stream = await response.Content
						.ReadAsStreamAsync(cancellationToken)
						.ConfigureAwait(false))
					{
						var release = await JsonSerializer.DeserializeAsync<GitHubRelease>(
							stream,
							_serializerOptions,
							cancellationToken)
							.ConfigureAwait(false);

						if (string.IsNullOrWhiteSpace(release?.TagName))
						{
							_logger.LogWarning(
								"GitHub Releases не вернул идентификатор версии.");

							return null;
						}

						var remoteVersionText = release.TagName.TrimStart('v', 'V');

						if (!Version.TryParse(remoteVersionText, out var remoteVersion))
						{
							_logger.LogWarning(
								"GitHub Releases вернул некорректную версию: {Version}.",
								remoteVersionText);

							return null;
						}

						var localVersion = Assembly.GetEntryAssembly()?.GetName().Version
							?? Assembly.GetExecutingAssembly().GetName().Version;

						if (localVersion is null || remoteVersion <= localVersion)
						{
							return null;
						}

						var asset = release.Assets?.FirstOrDefault(IsValidUpdateAsset);

						var unavailableMessage = asset is null
							? "Автоматическая установка недоступна: в релизе отсутствует подходящий ZIP-архив с проверяемой SHA-256 контрольной суммой."
							: null;

						_logger.LogInformation(
							"Доступно обновление AiChatDesktop: {CurrentVersion} -> {AvailableVersion}.",
							UpdateConstants.FormatVersion(localVersion),
							UpdateConstants.FormatVersion(remoteVersion));

						return new UpdateInfo(
							localVersion,
							remoteVersion,
							release.Body ?? string.Empty,
							asset,
							unavailableMessage);
					}
				}
			}
		}
		#endregion
	}
}
