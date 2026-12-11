namespace AiChatDesktop.Models.Dto;

/// <summary>
/// Событие SSE-потока, полученное от API.
/// </summary>
public class StreamEvent
{
    /// <summary>
    /// Тип события SSE.
    /// </summary>
    public string EventType
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Сырые данные события в формате JSON.
    /// </summary>
    public string Data
    {
        get;
        set;
    } = string.Empty;
}
