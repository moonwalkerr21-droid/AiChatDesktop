namespace AiChatDesktop.Providers.Constants
{
	/// <summary>
	/// Константы OpenAI-совместимого API.
	/// </summary>
	public static class OpenAiConstants
	{
		/// <summary>
		/// Путь к Chat Completions.
		/// </summary>
		public const string ChatPath = "/v1/chat/completions";

		/// <summary>
		/// Путь к Responses API.
		/// </summary>
		public const string ResponsesPath = "/v1/responses";

		/// <summary>
		/// Маркер окончания SSE-потока для Chat Completions.
		/// </summary>
		public const string DoneMarker = "[DONE]";
	}
}
