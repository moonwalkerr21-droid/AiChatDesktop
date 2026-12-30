namespace AiChatDesktop.Core.Enums
{
	/// <summary>
	/// Формат серверного веб-поиска.
	/// </summary>
	public enum WebSearchRoute
	{
		/// <summary>Поиск недоступен.</summary>
		None,

		/// <summary>Инструмент web_search в Responses API.</summary>
		Responses,

		/// <summary>Инструмент поиска в Anthropic Messages.</summary>
		Anthropic,

		/// <summary>Серверный поиск DeepSeek в Chat Completions.</summary>
		DeepSeek
	}
}
