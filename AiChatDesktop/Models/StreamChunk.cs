namespace AiChatDesktop.Models;

public class StreamChunk
{
    public StreamChunkType Type { get; set; }
    public string Text { get; set; } = string.Empty;
    public long? InputTokens { get; set; }
    public long? OutputTokens { get; set; }
}
