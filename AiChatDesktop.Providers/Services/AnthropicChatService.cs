using System.Runtime.CompilerServices;
using AiChatDesktop.Core.Enums;
using AiChatDesktop.Core.Exceptions;
using AiChatDesktop.Core.Interfaces;
using AiChatDesktop.Core.Models;
using AiChatDesktop.Providers.Constants;
using AiChatDesktop.Providers.Networking;
using AiChatDesktop.Providers.Streaming;
using Microsoft.Extensions.Logging;

namespace AiChatDesktop.Providers.Services
{
	/// <summary>
	/// Сервис генерации ответов через Anthropic Messages API.
	/// </summary>
	public sealed class AnthropicChatService : IChatCompletionService
	{
		#region Data
		#region Fields
		private readonly HttpClient _client;

		private readonly IModelCapabilitiesService _capabilities;

		private readonly IChatStorageService _storage;

		private readonly ILogger<AnthropicChatService> _logger;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует новый экземпляр типа <see cref="AnthropicChatService" />.
		/// </summary>
		/// <param name="client">HTTP-клиент провайдера.</param>
		/// <param name="capabilities">Сервис проверки возможностей модели.</param>
		/// <param name="storage">Хранилище истории чатов.</param>
		/// <param name="logger">Журнал событий.</param>
		public AnthropicChatService(
			HttpClient client,
			IModelCapabilitiesService capabilities,
			IChatStorageService storage,
			ILogger<AnthropicChatService> logger
		)
		{
			_client = client
				?? throw new ArgumentNullException(nameof(client));
			_capabilities = capabilities
				?? throw new ArgumentNullException(nameof(capabilities));
			_storage = storage
				?? throw new ArgumentNullException(nameof(storage));
			_logger = logger
				?? throw new ArgumentNullException(nameof(logger));
		}
		#endregion

		#region Private
		private static (bool Adaptive, object? Thinking) SelectThinking(string model)
		{
			bool Is(string family)
			{
				return model.Contains(
					family,
					StringComparison.OrdinalIgnoreCase);
			}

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

			return (adaptive, thinking);
		}

		private object BuildPayload(
			IReadOnlyList<Message> messages,
			string model,
			AppSettings settings,
			ChatEndpoint endpoint,
			bool enableWebSearch,
			CancellationToken cancellationToken
		)
		{
			var input = RequestMessages.Build(
				messages,
				model,
				endpoint,
				settings,
				_capabilities,
				_storage,
				cancellationToken);

			var (adaptive, thinking) = SelectThinking(model);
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
					? new
					{
						include_usage = true
					}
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
		#endregion

		#region IChatCompletionService members
		/// <inheritdoc />
		public async IAsyncEnumerable<StreamChunk> StreamMessageAsync(
			IReadOnlyList<Message> messages,
			string model,
			AppSettings settings,
			bool enableWebSearch,
			[EnumeratorCancellation] CancellationToken cancellationToken
		)
		{
			if (enableWebSearch
				&& !_capabilities.SupportsWebSearch(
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

			using (var request = new HttpRequestMessage(
				HttpMethod.Post,
				ChatTransport.Url(settings, path)))
			{
				request.Headers.Add(
					AnthropicConstants.HeaderApiKey,
					settings.ApiKey);

				request.Headers.Add(
					AnthropicConstants.HeaderVersion,
					AnthropicConstants.ApiVersion);

				var beta = AnthropicConstants.PromptCachingBeta;

				if (model.Contains("claude-3-7", StringComparison.OrdinalIgnoreCase))
				{
					beta += "," + AnthropicConstants.InterleavedThinkingBeta;
				}

				request.Headers.Add(
					AnthropicConstants.HeaderBeta,
					beta);

				using (var response = await ChatTransport.SendAsync(
					_client,
					request,
					() => BuildPayload(messages, model, settings, endpoint, enableWebSearch, cancellationToken),
					_logger,
					cancellationToken)
					.ConfigureAwait(false))
				{
					await foreach (var chunk in ChatStreamReader.ReadAsync(
						response,
						endpoint,
						cancellationToken)
						.ConfigureAwait(false))
					{
						yield return chunk;
					}
				}
			}
		}
		#endregion
	}
}
