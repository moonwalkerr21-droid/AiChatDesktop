namespace AiChatDesktop.Providers.OpenAiCompatible;

/// <summary>
/// Константы, специфичные для OpenAI-совместимого API.
/// </summary>
public static class OpenAiConstants
{
	/// <summary>
	/// Путь к Chat Completions.
	/// </summary>
	public const string ChatPath = "/v1/chat/completions";

	/// <summary>
	/// Маркер окончания SSE-потока.
	/// </summary>
	public const string DoneMarker = "[DONE]";
}