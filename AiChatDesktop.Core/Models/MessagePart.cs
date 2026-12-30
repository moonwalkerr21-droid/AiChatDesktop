namespace AiChatDesktop.Core.Models
{
	/// <summary>
	/// Представляет отдельную часть сообщения.
	/// </summary>
	public sealed class MessagePart
	{
		/// <summary>
		/// Признак блока кода.
		/// </summary>
		public bool IsCode
		{
			get;
			init;
		}

		/// <summary>
		/// Язык программирования.
		/// </summary>
		public string Language
		{
			get;
			init;
		} = string.Empty;

		/// <summary>
		/// Содержимое части сообщения.
		/// </summary>
		public string Content
		{
			get;
			init;
		} = string.Empty;

		/// <summary>
		/// Признак сообщения пользователя.
		/// </summary>
		public bool IsUser
		{
			get;
			init;
		}
	}
}
