namespace AiChatDesktop.Models;

/// <summary>
/// Настройки приложения.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Базовый URL API-шлюза.
    /// </summary>
    public string BaseUrl
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// API-ключ для доступа к шлюзу.
    /// </summary>
    public string ApiKey
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Системный промпт, передаваемый в каждом запросе.
    /// </summary>
    public string SystemPrompt
    {
        get;
        set;
    } = string.Empty;
}
