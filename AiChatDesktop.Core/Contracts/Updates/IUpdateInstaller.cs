namespace AiChatDesktop.Services.Interfaces.Updates;

/// <summary>
/// Предоставляет операции запуска установки подготовленного обновления.
/// </summary>
public interface IUpdateInstaller
{
    /// <summary>
    /// Запускает отдельный процесс установки обновления.
    /// </summary>
    /// <param name="stagingDirectory">Каталог подготовленных файлов.</param>
    /// <param name="appDirectory">Каталог установленного приложения.</param>
    /// <param name="keepSettings">Признак сохранения пользовательских настроек.</param>
    void LaunchUpdater(
        string stagingDirectory,
        string appDirectory,
        bool keepSettings);
}