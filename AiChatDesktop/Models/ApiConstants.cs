namespace AiChatDesktop.Models;

/// <summary>
/// Константы для работы с API.
/// </summary>
public static class ApiConstants
{
    public const string AnthropicHeaderApiKey = "x-api-key";
    public const string AnthropicHeaderVersion = "anthropic-version";
    public const string AnthropicHeaderBeta = "anthropic-beta";
    public const string AnthropicVersion = "2023-06-01";
    public const string AnthropicPromptCachingBeta = "prompt-caching-2024-07-31";
    public const string AnthropicMessagesPath = "/anthropic/v1/messages";
    public const string AnthropicCacheControlEphemeral = "ephemeral";

    public const string OpenAiHeaderAuthorization = "Authorization";
    public const string OpenAiBearerPrefix = "Bearer ";
    public const string OpenAiChatPath = "/v1/chat/completions";

    public const string DefaultAnthropicUrl = "https://proxyapi.ru";

    public const string DefaultOpenAiUrl = "https://api.deepseek.com";

    public const string DefaultAnthropicModel = "claude-sonnet-4-5";
    public const string DefaultOpenAiModel = "deepseek-chat";
}
