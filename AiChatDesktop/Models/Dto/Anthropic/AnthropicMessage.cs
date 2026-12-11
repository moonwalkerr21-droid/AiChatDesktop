using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.Anthropic;

/// <summary>
/// Сообщение в формате Anthropic Messages API.
/// </summary>
public class AnthropicMessage
{
    /// <summary>
    /// Роль: "user" или "assistant".
    /// </summary>
    [JsonPropertyName("role")]
    public string Role
    {
        get;
        set;
    } = "user";

    /// <summary>
    /// Блоки контента сообщения.
    /// </summary>
    [JsonPropertyName("content")]
    public List<AnthropicContent> Content
    {
        get;
        set;
    } = new();
}
