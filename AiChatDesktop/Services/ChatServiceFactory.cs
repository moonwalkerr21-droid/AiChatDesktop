using AiChatDesktop.Models.Enums;
using AiChatDesktop.Providers.Anthropic;
using AiChatDesktop.Providers.OpenAiCompatible;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AiChatDesktop.Services;

/// <summary>
/// Фабрика API-сервисов. Формат API хранится в самом чате и не выводится повторно
/// из model id: один и тот же идентификатор может использоваться разными шлюзами.
/// </summary>
public class ChatServiceFactory
{
	private readonly IServiceProvider _serviceProvider;

	public ChatServiceFactory(IServiceProvider serviceProvider)
	{
		_serviceProvider = serviceProvider;
	}

	public IChatCompletionService GetService(ProviderType provider)
	{
		return provider switch
		{
			ProviderType.Anthropic => _serviceProvider.GetRequiredService<AnthropicChatService>(),
			ProviderType.OpenAiCompatible => _serviceProvider.GetRequiredService<OpenAiChatService>(),
			_ => throw new InvalidOperationException($"Неизвестный провайдер: {provider}")
		};
	}
}