using AiChatDesktop.Models.Enums;
using AiChatDesktop.Providers.Anthropic;
using AiChatDesktop.Providers.OpenAiCompatible;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AiChatDesktop.Services;

/// <summary>
/// Фабрика для получения нужного сервиса чата на основе провайдера.
/// </summary>
public class ChatServiceFactory
{
	private readonly IServiceProvider _serviceProvider;

	/// <summary>
	/// Создаёт фабрику с доступом к DI-контейнеру.
	/// </summary>
	public ChatServiceFactory(IServiceProvider serviceProvider)
	{
		_serviceProvider = serviceProvider;
	}

	/// <summary>
	/// Возвращает нужную реализацию <see cref="IChatCompletionService"/>.
	/// </summary>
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