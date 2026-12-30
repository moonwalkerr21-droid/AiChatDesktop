namespace AiChatDesktop.Core.Enums
{
	/// <summary>
	/// Тип стриминга.
	/// </summary>
	public enum StreamChunkType
	{
		/// <summary>
		/// Содержит фрагмент ответа модели.
		/// </summary>
		Content,
		/// <summary>
		/// Содержит фрагмент размышлений модели.
		/// </summary>
		Reasoning,
		/// <summary>
		/// Содержит статистику расхода токенов.
		/// </summary>
		Usage
	}
}
