using AiChatDesktop.Models.Enums;

namespace AiChatDesktop.Models;

/// <summary>
/// Каталог доступных моделей (статический справочник).
/// </summary>
public static class ModelCatalog
{
    /// <summary>
    /// Все известные модели с русскими названиями.
    /// </summary>
    public static IReadOnlyList<ModelInfo> All { get; } = new List<ModelInfo>
    {
        new()
        {
            Id = "claude-3-5-sonnet",
            DisplayName = "Claude 3.5 Sonnet",
            Provider = ProviderType.Anthropic
        },
        new()
        {
            Id = "claude-3-5-sonnet-v2",
            DisplayName = "Claude 3.5 Sonnet v2",
            Provider = ProviderType.Anthropic
        },
        new()
        {
            Id = "claude-3-opus",
            DisplayName = "Claude 3 Opus",
            Provider = ProviderType.Anthropic },
        new()
        {
            Id = "claude-3-haiku",
            DisplayName = "Claude 3 Haiku",
            Provider = ProviderType.Anthropic },
        new()
        {
            Id = "claude-sonnet-4-5",
            DisplayName = "Claude Sonnet 4.5",
            Provider = ProviderType.Anthropic },
        new()
        {
            Id = "claude-haiku-4-5",
            DisplayName = "Claude Haiku 4.5",
            Provider = ProviderType.Anthropic },
        new()
        {
            Id = "claude-opus-4",
            DisplayName = "Claude Opus 4",
            Provider = ProviderType.Anthropic
        },

        new()
        {
            Id = "deepseek-chat",
            DisplayName = "DeepSeek Chat (V3)",
            Provider = ProviderType.OpenAiCompatible
        },
        new()
        {
            Id = "deepseek-reasoner",
            DisplayName = "DeepSeek Reasoner (R1)",
            Provider = ProviderType.OpenAiCompatible
        },
        new()
        {
            Id = "deepseek-coder",
            DisplayName = "DeepSeek Coder",
            Provider = ProviderType.OpenAiCompatible
        },

        new()
        {
            Id = "deepseek/deepseek-v4-flash",
            DisplayName = "DeepSeek v4 Flash (ProxyAPI)",
            Provider = ProviderType.OpenAiCompatible
        },
        new()
        {
            Id = "deepseek/deepseek-v4.1-flash",
            DisplayName = "DeepSeek v4.1 Flash (ProxyAPI)",
            Provider = ProviderType.OpenAiCompatible
        },
        new()
        {
            Id = "deepseek/deepseek-chat",
            DisplayName = "DeepSeek Chat (ProxyAPI)",
            Provider = ProviderType.OpenAiCompatible
        },
        new()
        {
            Id = "deepseek/deepseek-reasoner",
            DisplayName = "DeepSeek Reasoner (ProxyAPI)",
            Provider = ProviderType.OpenAiCompatible
        },
    };

    /// <summary>
    /// Возвращает модели для конкретного провайдера.
    /// </summary>
    public static IReadOnlyList<ModelInfo> GetForProvider(ProviderType provider)
        => All.Where(m => m.Provider == provider).ToList();

    /// <summary>
    /// Возвращает отображаемое имя модели по её ID (или сам ID, если модель неизвестна).
    /// </summary>
    public static string GetDisplayName(string? modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            return string.Empty;
        }

        var model = All.FirstOrDefault(m => m.Id.Equals(modelId, StringComparison.OrdinalIgnoreCase));
        return model?.DisplayName ?? modelId;
    }
}
