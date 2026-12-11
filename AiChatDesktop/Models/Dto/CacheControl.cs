using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto;

/// <summary>
/// Управление кэшированием контента.
/// </summary>
public class CacheControl
{
    /// <summary>
    /// Тип кэширования. Для Anthropic — "ephemeral".
    /// </summary>
    [JsonPropertyName("type")]
    public string Type
    {
        get;
        set;
    } = "ephemeral";
}
