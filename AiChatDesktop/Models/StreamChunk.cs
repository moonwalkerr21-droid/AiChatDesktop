namespace AiChatDesktop.Models;

/// <summary>
/// Тип стриминга.
/// </summary>
public enum StreamChunkType
{
    Content,
    Reasoning
}

/// <summary>
/// Фрагмент стриминга.
/// </summary>
public class StreamChunk
{
    public StreamChunkType Type
    {
        get;
        set;
    }

    public string Text
    {
        get;
        set;
    } = string.Empty;
}
