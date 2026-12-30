namespace AiChatDesktop.Core.Exceptions
{
	/// <summary>
	/// Исключение при работе с локальным хранилищем.
	/// </summary>
	public class StorageException : AiChatException
	{
		#region .ctor
		/// <summary>
		/// Создаёт исключение с сообщением и внутренним исключением.
		/// </summary>
		/// <param name="message">Описание ошибки.</param>
		/// <param name="innerException">Исходное исключение.</param>
		public StorageException(
			string message,
			Exception innerException
		)
			: base(message, innerException) { }
		#endregion
	}
}
