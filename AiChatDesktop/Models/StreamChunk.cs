namespace AiChatDesktop.Models;

public enum StreamChunkType
{
    Content,
    Reasoning
}

/// <summary>
/// Фрагмент стриминга (обычный ответ или размышления).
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
