namespace AiChatDesktop.Providers.Constants
{
	/// <summary>
	/// Константы, специфичные для Anthropic Messages API.
	/// </summary>
	public static class AnthropicConstants
	{
		#region Data
		#region Consts
		/// <summary>
		/// Заголовок с API-ключом.
		/// </summary>
		public const string HeaderApiKey = "x-api-key";

		/// <summary>
		/// Заголовок с версией Anthropic API.
		/// </summary>
		public const string HeaderVersion = "anthropic-version";

		/// <summary>
		/// Заголовок с бета-функциями.
		/// </summary>
		public const string HeaderBeta = "anthropic-beta";

		/// <summary>
		/// Версия Anthropic API.
		/// </summary>
		public const string ApiVersion = "2023-06-01";

		/// <summary>
		/// Бета-идентификатор prompt caching.
		/// </summary>
		public const string PromptCachingBeta = "prompt-caching-2024-07-31";

		/// <summary>
		/// Бета-идентификатор interleaved thinking (Claude 3.7).
		/// </summary>
		public const string InterleavedThinkingBeta = "interleaved-thinking-2025-05-14";

		/// <summary>
		/// Тип кэширования для prompt caching.
		/// </summary>
		public const string CacheControlEphemeral = "ephemeral";

		/// <summary>
		/// Путь к Anthropic Messages API при работе через ProxyAPI.
		/// </summary>
		public const string ProxyMessagesPath = "/v1/messages";

		/// <summary>
		/// Путь к Anthropic Messages API при прямом подключении.
		/// </summary>
		public const string DirectMessagesPath = "/v1/messages";
		#endregion
		#endregion
	}
}
