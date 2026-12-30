using AiChatDesktop.Core.Enums;

namespace AiChatDesktop.Core.Models;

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

	/// <summary>
	/// Входные токены с учётом кеша.
	/// </summary>
	public long? InputTokens
	{
		get;
		set;
	}

	/// <summary>
	/// Сгенерированные токены.
	/// </summary>
	public long? OutputTokens
	{
		get;
		set;
	}
}
