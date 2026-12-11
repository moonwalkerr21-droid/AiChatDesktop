using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.OpenAi;

/// <summary>
/// Сообщение в формате OpenAI API.
/// </summary>
public class OpenAiMessage
{
    /// <summary>
    /// Роль.
    /// </summary>
    [JsonPropertyName("role")]
    public string Role
    {
        get;
        set;
    } = "user";

    /// <summary>
    /// Текстовое содержимое сообщения.
    /// </summary>
    [JsonPropertyName("content")]
    public string Content
    {
        get;
        set;
    } = string.Empty;
}
