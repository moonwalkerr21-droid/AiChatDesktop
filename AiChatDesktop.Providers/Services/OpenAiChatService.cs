using System.Runtime.CompilerServices;
using AiChatDesktop.Core.Common;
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
	/// Сервис генерации ответов через OpenAI-совместимый API.
	/// </summary>
	public sealed class OpenAiChatService : IChatCompletionService
	{
		#region Data
		#region Fields
		private readonly HttpClient _client;

		private readonly IModelCapabilitiesService _capabilities;

		private readonly IChatStorageService _storage;

		private readonly ILogger<OpenAiChatService> _logger;
		#endregion
		#endregion

		#region .ctor
		/// <summary>
		/// Инициализирует новый экземпляр типа <see cref="OpenAiChatService" />.
		/// </summary>
		/// <param name="client">HTTP-клиент провайдера.</param>
		/// <param name="capabilities">Сервис проверки возможностей модели.</param>
		/// <param name="storage">Хранилище истории чатов.</param>
		/// <param name="logger">Журнал событий.</param>
		public OpenAiChatService(
			HttpClient client,
			IModelCapabilitiesService capabilities,
			IChatStorageService storage,
			ILogger<OpenAiChatService> logger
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
		private object BuildPayload(
			IReadOnlyList<Message> messages,
			string model,
			AppSettings settings,
			ChatEndpoint endpoint,
			bool enableWebSearch,
			CancellationToken cancellationToken
		)
		{
			var responses = endpoint == ChatEndpoint.Responses;

			var input = RequestMessages.Build(
				messages,
				model,
				endpoint,
				settings,
				_capabilities,
				_storage,
				cancellationToken);

			if (responses)
			{
				return new
				{
					model,
					stream = true,
					instructions = string.IsNullOrWhiteSpace(settings.SystemPrompt)
						? null
						: settings.SystemPrompt,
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
				input.Insert(
					0,
					new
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
					? new
					{
						include_usage = true
					}
					: null,
				tools = enableWebSearch
					? new[]
					{
						new
						{
							type = "deepseek_web_search"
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
			var route = enableWebSearch
				? _capabilities.Resolve(model, ProviderType.OpenAiCompatible, settings).SearchRoute
				: WebSearchRoute.None;

			if (enableWebSearch && route == WebSearchRoute.None)
			{
				throw new ApiException($"Для модели «{model}» в этом профиле веб-поиск недоступен.");
			}

			var responses = route == WebSearchRoute.Responses;

			var endpoint = responses
				? ChatEndpoint.Responses
				: ChatEndpoint.ChatCompletions;

			var path = responses
				? OpenAiConstants.ResponsesPath
				: OpenAiConstants.ChatPath;

			using (var request = new HttpRequestMessage(
				HttpMethod.Post,
				ChatTransport.Url(settings, path)))
			{
				request.Headers.Add(
					ApiConstants.AuthorizationHeader,
					ApiConstants.BearerPrefix + settings.ApiKey);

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
