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
/// Сервис генерации ответов через Anthropic Messages API.
/// </summary>
public sealed class AnthropicChatService(
	HttpClient client,
	IModelCapabilitiesService capabilities,
	IChatStorageService storage,
	ILogger<AnthropicChatService> logger) : IChatCompletionService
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
				ProviderType.Anthropic,
				settings.ApiSource))
		{
			throw new ApiException(
				$"Веб-поиск не настроен для модели «{model}».");
		}

		const ChatEndpoint endpoint = ChatEndpoint.Anthropic;

		var path = settings.ApiSource == ApiSourceType.ProxyApi
			? AnthropicConstants.ProxyMessagesPath
			: AnthropicConstants.DirectMessagesPath;

		bool Is(string family)
		{
			return model.Contains(
				family,
				StringComparison.OrdinalIgnoreCase);
		}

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

			var adaptive = Is("claude-opus-4-6")
						   || Is("claude-sonnet-4-6")
						   || Is("claude-opus-5")
						   || Is("claude-sonnet-5");

			object? thinking = null;

			if (adaptive)
			{
				thinking = new
				{
					type = "adaptive",
					display = "summarized"
				};
			}
			else if (Is("claude-3-7")
					 || Is("claude-opus-4")
					 || Is("claude-sonnet-4")
					 || Is("claude-haiku-4"))
			{
				thinking = new
				{
					type = "enabled",
					budget_tokens = 4096
				};
			}

			return new
			{
				model,
				stream = true,
				max_tokens = 8192,

				system = string.IsNullOrWhiteSpace(settings.SystemPrompt)
					? null
					: settings.SystemPrompt,

				messages = input,
				stream_options = settings.ApiSource == ApiSourceType.ProxyApi
					|| Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var address)
						&& address.Host.Equals("api.openai.com", StringComparison.OrdinalIgnoreCase)
					? new { include_usage = true }
					: null,

				thinking,

				output_config = adaptive
					? new
					{
						effort = "medium"
					}
					: null,

				tools = enableWebSearch
					? new[]
					{
						new
						{
							type = "web_search_20250305",
							name = "web_search"
						}
					}
					: null
			};
		}

		using var request = new HttpRequestMessage(
			HttpMethod.Post,
			ChatTransport.Url(settings, path));

		request.Headers.Add(
			AnthropicConstants.HeaderApiKey,
			settings.ApiKey);

		request.Headers.Add(
			AnthropicConstants.HeaderVersion,
			AnthropicConstants.ApiVersion);

		var beta = AnthropicConstants.PromptCachingBeta;

		if (Is("claude-3-7"))
		{
			beta += "," + AnthropicConstants.InterleavedThinkingBeta;
		}

		request.Headers.Add(
			AnthropicConstants.HeaderBeta,
			beta);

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
