using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.OpenAi;

/// <summary>
/// Чанк потокового ответа от API.
/// </summary>
public class OpenAiStreamChunk
{
    /// <summary>
    /// Идентификатор ответа.
    /// </summary>
    [JsonPropertyName("id")]
    public string Id
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Список вариантов ответа.
    /// </summary>
    [JsonPropertyName("choices")]
    public List<OpenAiChoice> Choices
    {
        get;
        set;
    } = new();
}

/// <summary>
/// Вариант ответа в чанке OpenAI API.
/// </summary>
public class OpenAiChoice
{
    /// <summary>
    /// Дельта с текстом.
    /// </summary>
    [JsonPropertyName("delta")]
    public OpenAiDelta Delta
    {
        get;
        set;
    } = new();

    /// <summary>
    /// Причина завершения генерации.
    /// </summary>
    [JsonPropertyName("finish_reason")]
    public string? FinishReason
    {
        get;
        set;
    }
}
