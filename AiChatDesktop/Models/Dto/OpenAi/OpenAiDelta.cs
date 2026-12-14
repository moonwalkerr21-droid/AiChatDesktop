using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.OpenAi;

/// <summary>
/// Фрагмент ответа в потоке OpenAI API.
/// </summary>
public class OpenAiDelta
{
    /// <summary>
    /// Текстовая часть ответа.
    /// </summary>
    [JsonPropertyName("content")]
    public string? Content
    {
        get;
        set;
    }

    /// <summary>
    /// Размышления модели (оригинальное поле DeepSeek).
    /// </summary>
    [JsonPropertyName("reasoning_content")]
    public string? ReasoningContent
    {
        get;
        set;
    }

    /// <summary>
    /// Размышления модели.
    /// </summary>
    [JsonPropertyName("reasoning")]
    public string? Reasoning
    {
        get;
        set;
    }

    /// <summary>
    /// Роль отправителя.
    /// </summary>
    [JsonPropertyName("role")]
    public string? Role
    {
        get;
        set;
    }
}
