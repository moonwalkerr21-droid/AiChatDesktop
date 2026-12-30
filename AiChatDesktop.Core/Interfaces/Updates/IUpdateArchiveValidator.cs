namespace AiChatDesktop.Services.Interfaces.Updates;

/// <summary>
/// Предоставляет операции проверки и подготовки архивов обновлений.
/// </summary>
public interface IUpdateArchiveValidator
{
    /// <summary>
    /// Проверяет архив и подготавливает его содержимое к установке.
    /// </summary>
    /// <param name="zipPath">Путь к архиву обновления.</param>
    /// <param name="stagingDirectory">Каталог подготовки файлов.</param>
    void ExtractAndPrepare(
        string zipPath,
        string stagingDirectory);
}