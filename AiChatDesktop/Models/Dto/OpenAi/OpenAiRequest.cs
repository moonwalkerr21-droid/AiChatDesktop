using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.OpenAi;

/// <summary>
/// Тело запроса к OpenAI-совместимому API.
/// </summary>
public class OpenAiRequest
{
    /// <summary>
    /// Идентификатор модели.
    /// </summary>
    [JsonPropertyName("model")]
    public string Model
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Список сообщений диалога.
    /// </summary>
    [JsonPropertyName("messages")]
    public List<OpenAiMessage> Messages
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
