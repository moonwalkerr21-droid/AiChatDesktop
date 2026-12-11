namespace AiChatDesktop.Models;

/// <summary>
/// Прикреплённый к сообщению файл.
/// </summary>
public class Attachment
{
    /// <summary>
    /// Имя файла.
    /// </summary>
    public string FileName
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Текстовое содержимое файла.
    /// </summary>
    public string Content
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Размер файла в байтах.
    /// </summary>
    public long SizeBytes
    {
        get;
        set;
    }
}
