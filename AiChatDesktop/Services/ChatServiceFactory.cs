using AiChatDesktop.Models.Enums;
using AiChatDesktop.Providers.Anthropic;
using AiChatDesktop.Providers.OpenAiCompatible;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AiChatDesktop.Services;

/// <summary>
/// Фабрика для получения нужного сервиса чата.
/// </summary>
public class ChatServiceFactory
{
	private readonly IServiceProvider _serviceProvider;
	private readonly IModelCapabilitiesService _modelCapabilities;

	/// <summary>
	/// Создаёт фабрику с доступом к DI-контейнеру и сервису возможностей моделей.
	/// </summary>
	public ChatServiceFactory(
		IServiceProvider serviceProvider,
		IModelCapabilitiesService modelCapabilities)
	{
		_serviceProvider = serviceProvider;
		_modelCapabilities = modelCapabilities;
	}

	/// <summary>
	/// Возвращает сервис для указанного провайдера, источника и режима поиска.
	/// </summary>
	public IChatCompletionService GetService(
		ProviderType provider,
		ApiSourceType apiSource,
		string modelId,
		bool enableWebSearch)
	{
		if (enableWebSearch && apiSource == ApiSourceType.ProxyApi)
		{
			if (_modelCapabilities.IsAnthropicModel(modelId))
			{
				return _serviceProvider.GetRequiredService<AnthropicChatService>();
			}

			return _serviceProvider.GetRequiredService<OpenAiChatService>();
		}

		return provider switch
		{
			ProviderType.Anthropic => _serviceProvider.GetRequiredService<AnthropicChatService>(),
			ProviderType.OpenAiCompatible => _serviceProvider.GetRequiredService<OpenAiChatService>(),
			_ => throw new InvalidOperationException($"Неизвестный провайдер: {provider}")
		};
	}
}