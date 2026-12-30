using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiChatDesktop.Core.Common;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Models;
using Microsoft.Extensions.Logging;

namespace AiChatDesktop.Providers.Networking
{
	/// <summary>
	/// Общий HTTP-транспорт API-провайдеров.
	/// </summary>
	internal static class ChatTransport
	{
		#region Data
		#region Fields
		private static readonly JsonSerializerOptions _options =
			new(JsonSerializerDefaults.Web)
			{
				DefaultIgnoreCondition =
					JsonIgnoreCondition.WhenWritingNull
			};
		#endregion
		#endregion

		#region Public
		/// <summary>
		/// Формирует адрес API-запроса.
		/// </summary>
		/// <param name="settings">Настройки подключения.</param>
		/// <param name="path">Относительный путь API.</param>
		public static string Url(
			AppSettings settings,
			string path
		)
		{
			if (settings.ApiSource == ApiSourceType.ProxyApi)
			{
				return ApiConstants.ProxyApiBaseUrl + path;
			}

			if (!ApiBaseUrlValidator.TryNormalize(
				settings.BaseUrl,
				out var url,
				out var error))
			{
				throw new ApiException(error);
			}

			return url.EndsWith(
				"/v1",
				StringComparison.OrdinalIgnoreCase)
				&& path.StartsWith("/v1/")
				? url + path[3..]
				: url + path;
		}

		/// <summary>
		/// Подготавливает тело запроса и отправляет его API-провайдеру.
		/// </summary>
		/// <param name="client">HTTP-клиент.</param>
		/// <param name="request">Исходящий запрос.</param>
		/// <param name="build">Функция формирования тела запроса.</param>
		/// <param name="logger">Журнал событий.</param>
		/// <param name="cancellationToken">Токен отмены.</param>
		public static async Task<HttpResponseMessage> SendAsync(
			HttpClient client,
			HttpRequestMessage request,
			Func<object> build,
			ILogger logger,
			CancellationToken cancellationToken
		)
		{
			var body = await Task.Run(build, cancellationToken)
				.ConfigureAwait(false);

			cancellationToken.ThrowIfCancellationRequested();

			request.Content = JsonContent.Create(
				body,
				options: _options);

			var response = await client.SendAsync(
				request,
				HttpCompletionOption.ResponseHeadersRead,
				cancellationToken)
				.ConfigureAwait(false);

			if (response.IsSuccessStatusCode)
			{
				return response;
			}

			using (response)
			{
				var code = (int)response.StatusCode;

				logger.LogError(
					"API вернул HTTP {StatusCode}.",
					code);

				var preview = await HttpContentPreviewReader
					.ReadPreviewAsync(
						response.Content,
						cancellationToken)
					.ConfigureAwait(false);

				throw new ApiException(
					$"HTTP {code}: {preview}",
					code);
			}
		}
		#endregion
	}
}
