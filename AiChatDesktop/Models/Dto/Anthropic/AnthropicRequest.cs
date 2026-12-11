using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.Anthropic;

/// <summary>
/// Тело запроса к Anthropic Messages API.
/// </summary>
public class AnthropicRequest
{
    /// <summary>
    /// Технический идентификатор модели.
    /// </summary>
    [JsonPropertyName("model")]
    public string Model
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Максимальное количество токенов в ответе.
    /// </summary>
    [JsonPropertyName("max_tokens")]
    public int MaxTokens
    {
        get;
        set;
    } = 8192;

    /// <summary>
    /// Системный промпт.
    /// </summary>
    [JsonPropertyName("system")]
    public string? System
    {
        get;
        set;
    }

    /// <summary>
    /// Список сообщений диалога.
    /// </summary>
    [JsonPropertyName("messages")]
    public List<AnthropicMessage> Messages
    {
        get;
        set;
    } = new();

    /// <summary>
    /// Признак потоковой передачи.
    /// </summary>
    [JsonPropertyName("stream")]
    public bool Stream
    {
        get;
        set;
    } = true;
}