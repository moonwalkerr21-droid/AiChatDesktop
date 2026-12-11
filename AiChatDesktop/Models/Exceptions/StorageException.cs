namespace AiChatDesktop.Models.Exceptions;

/// <summary>
/// Исключение при работе с локальным хранилищем.
/// </summary>
public class StorageException : AiChatException
{
    /// <summary>
    /// Создаёт исключение с сообщением.
    /// </summary>
    /// <param name="message">Описание ошибки.</param>
    public StorageException(string message) : base(message) { }

    /// <summary>
    /// Создаёт исключение с сообщением и внутренним исключением.
    /// </summary>
    /// <param name="message">Описание ошибки.</param>
    /// <param name="innerException">Исходное исключение.</param>
    public StorageException(string message, Exception innerException)
        : base(message, innerException) { }
}
