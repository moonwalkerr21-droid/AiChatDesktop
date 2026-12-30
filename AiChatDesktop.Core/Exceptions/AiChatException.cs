namespace AiChatDesktop.Core.Exceptions
{
	/// <summary>
	/// Базовое доменное исключение приложения.
	/// </summary>
	public class AiChatException : Exception
	{
		#region .ctor
		/// <summary>
		/// Создаёт исключение с сообщением.
		/// </summary>
		/// <param name="message">Описание ошибки.</param>
		public AiChatException(string message)
			: base(message) { }

		/// <summary>
		/// Создаёт исключение с сообщением и внутренним исключением.
		/// </summary>
		/// <param name="message">Описание ошибки.</param>
		/// <param name="innerException">Исходное исключение.</param>
		public AiChatException(
			string message,
			Exception innerException
		)
			: base(message, innerException) { }
		#endregion
	}
}
