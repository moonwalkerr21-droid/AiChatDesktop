using AiChatDesktop.Models.Enums;
using AiChatDesktop.Providers.Anthropic;
using AiChatDesktop.Providers.OpenAiCompatible;
using AiChatDesktop.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace AiChatDesktop.Services;

/// <summary>
/// Фабрика API-сервисов.
/// </summary>
public sealed class ChatServiceFactory : IChatServiceFactory
{
    #region Data
    private readonly IServiceProvider _serviceProvider;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует фабрику API-сервисов.
    /// </summary>
    /// <param name="serviceProvider">Поставщик зависимостей.</param>
    public ChatServiceFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider
            ?? throw new ArgumentNullException(nameof(serviceProvider));
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public IChatCompletionService GetService(ProviderType provider)
    {
        return provider switch
        {
            ProviderType.Anthropic =>
                _serviceProvider.GetRequiredService<AnthropicChatService>(),

            ProviderType.OpenAiCompatible =>
                _serviceProvider.GetRequiredService<OpenAiChatService>(),

            _ => throw new InvalidOperationException(
                $"Неизвестный провайдер: {provider}")
        };
    }
    #endregion
}