using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.Anthropic;

/// <summary>
/// Блок контента сообщения в формате Anthropic API.
/// </summary>
public class AnthropicContent
{
    /// <summary>
    /// Тип блока (в текущей реализации — "text").
    /// </summary>
    [JsonPropertyName("type")]
    public string Type
    {
        get;
        set;
    } = "text";

    /// <summary>
    /// Текстовое содержимое блока.
    /// </summary>
    [JsonPropertyName("text")]
    public string Text
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Опциональное управление кэшированием для prompt caching.
    /// </summary>
    [JsonPropertyName("cache_control")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CacheControl? CacheControl
    {
        get;
        set;
    }
}
