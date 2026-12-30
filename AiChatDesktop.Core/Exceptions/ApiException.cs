namespace AiChatDesktop.Core.Exceptions
{
	/// <summary>
	/// Исключение при работе с API.
	/// </summary>
	public class ApiException : AiChatException
	{
		#region Properties
		/// <summary>
		/// HTTP-статус ответа, если применимо.
		/// </summary>
		public int? StatusCode
		{
			get;
		}
		#endregion

		#region .ctor
		/// <summary>
		/// Создаёт исключение с сообщением и статусом.
		/// </summary>
		/// <param name="message">Описание ошибки.</param>
		/// <param name="statusCode">HTTP-статус ответа.</param>
		public ApiException(
			string message,
			int? statusCode = null
		)
			: base(message)
		{
			StatusCode = statusCode;
		}

		/// <summary>
		/// Создаёт исключение с сообщением, статусом и внутренним исключением.
		/// </summary>
		/// <param name="message">Описание ошибки.</param>
		/// <param name="innerException">Исходное исключение.</param>
		/// <param name="statusCode">HTTP-статус ответа.</param>
		public ApiException(
			string message,
			Exception innerException,
			int? statusCode = null
		)
			: base(message, innerException)
		{
			StatusCode = statusCode;
		}
		#endregion
	}
}
