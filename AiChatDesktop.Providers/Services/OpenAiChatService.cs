using AiChatDesktop.Core.Common;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Providers.Constants;
using AiChatDesktop.Providers.Networking;
using AiChatDesktop.Providers.Streaming;
using Microsoft.Extensions.Logging;
using System.Net.Http;
using System.Runtime.CompilerServices;

namespace AiChatDesktop.Providers.Services;

/// <summary>
/// Сервис генерации ответов через OpenAI-совместимый API.
/// </summary>
public sealed class OpenAiChatService(
	HttpClient client,
	IModelCapabilitiesService capabilities,
	IChatStorageService storage,
	ILogger<OpenAiChatService> logger) : IChatCompletionService
{
	#region Public
	/// <inheritdoc />
	public async IAsyncEnumerable<StreamChunk> StreamMessageAsync(
		IReadOnlyList<Message> messages,
		string model,
		AppSettings settings,
		bool enableWebSearch,
		[EnumeratorCancellation] CancellationToken cancellationToken)
	{
		if (enableWebSearch
			&& !capabilities.SupportsWebSearch(
				model,
				ProviderType.OpenAiCompatible,
				settings.ApiSource))
		{
			throw new ApiException(
				$"Веб-поиск не настроен для модели «{model}».");
		}

		var responses = enableWebSearch
						&& settings.ApiSource == ApiSourceType.ProxyApi;

		var endpoint = responses
			? ChatEndpoint.Responses
			: ChatEndpoint.ChatCompletions;

		var path = responses
			? OpenAiConstants.ResponsesPath
			: OpenAiConstants.ChatPath;

		object Build()
		{
			var input = RequestMessages.Build(
				messages,
				model,
				endpoint,
				settings,
				capabilities,
				storage,
				cancellationToken);

			if (responses)
			{
				return new
				{
					model,
					stream = true,
					instructions = settings.SystemPrompt,
					input,
					tools = new[]
					{
						new
						{
							type = "web_search"
						}
					}
				};
			}

			if (!string.IsNullOrWhiteSpace(settings.SystemPrompt))
			{
				input.Insert(0, new
				{
					role = "system",
					content = settings.SystemPrompt
				});
			}

			return new
			{
				model,
				stream = true,
				messages = input,
				stream_options = settings.ApiSource == ApiSourceType.ProxyApi
					|| Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var address)
						&& address.Host.Equals("api.openai.com", StringComparison.OrdinalIgnoreCase)
					? new { include_usage = true }
					: null,
				tools = enableWebSearch
					? new[]
					{
						new
						{
							type = "deepseek_web_search",
							name = "deepseek_web_search"
						}
					}
					: null
			};
		}

		using var request = new HttpRequestMessage(
			HttpMethod.Post,
			ChatTransport.Url(settings, path));

		request.Headers.Add(
			ApiConstants.AuthorizationHeader,
			ApiConstants.BearerPrefix + settings.ApiKey);

		using var response = await ChatTransport.SendAsync(
				client,
				request,
				Build,
				logger,
				cancellationToken)
			.ConfigureAwait(false);

		await foreach (var chunk in ChatStreamReader.ReadAsync(
				response,
				endpoint,
				cancellationToken)
			.ConfigureAwait(false))
		{
			yield return chunk;
		}
	}
	#endregion
}
