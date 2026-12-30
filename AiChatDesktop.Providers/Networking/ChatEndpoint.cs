namespace AiChatDesktop.Providers.Networking
{
	/// <summary>
	/// Формат API-запроса.
	/// </summary>
	internal enum ChatEndpoint
	{
		/// <summary>
		/// OpenAI Chat Completions API.
		/// </summary>
		ChatCompletions,

		/// <summary>
		/// OpenAI Responses API.
		/// </summary>
		Responses,

		/// <summary>
		/// Anthropic Messages API.
		/// </summary>
		Anthropic
	}
}
