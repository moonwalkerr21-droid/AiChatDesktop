namespace AiChatDesktop.Services.Interfaces;

/// <summary>
/// Сервис диалогов открытия и сохранения файлов.
/// </summary>
public interface IFileDialogService
{
    /// <summary>
    /// Открывает диалог выбора файла и возвращает путь или null при отмене.
    /// </summary>
    string? OpenFile(string filter, string title);

    /// <summary>
    /// Открывает диалог сохранения файла и возвращает путь или null при отмене.
    /// </summary>
    string? SaveFile(string filter, string title, string defaultFileName);
}
