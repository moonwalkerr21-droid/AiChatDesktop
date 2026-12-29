using AiChatDesktop.Infrastructure.Networking;
using AiChatDesktop.Models;
using AiChatDesktop.Models.Enums;
using AiChatDesktop.Models.Exceptions;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiChatDesktop.Providers;

/// <summary>
/// Общий HTTP-транспорт API-провайдеров.
/// </summary>
internal static class ChatTransport
{
	#region Data
	private static readonly JsonSerializerOptions Options =
		new(JsonSerializerDefaults.Web)
		{
			DefaultIgnoreCondition =
				JsonIgnoreCondition.WhenWritingNull
		};
	#endregion

	#region Public
	/// <summary>
	/// Формирует адрес API-запроса.
	/// </summary>
	public static string Url(
		AppSettings settings,
		string path)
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
	public static async Task<HttpResponseMessage> SendAsync(
		HttpClient client,
		HttpRequestMessage request,
		Func<object> build,
		ILogger logger,
		CancellationToken token)
	{
		var body = await Task.Run(build, token)
			.ConfigureAwait(false);

		token.ThrowIfCancellationRequested();

		request.Content = JsonContent.Create(
			body,
			options: Options);

		var response = await client.SendAsync(
				request,
				HttpCompletionOption.ResponseHeadersRead,
				token)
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
					token)
				.ConfigureAwait(false);

			throw new ApiException(
				$"HTTP {code}: {preview}",
				code);
		}
	}
	#endregion
}