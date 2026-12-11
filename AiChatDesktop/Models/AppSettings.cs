using AiChatDesktop.Models.Enums;

namespace AiChatDesktop.Models;

/// <summary>
/// Настройки приложения.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// Выбранный тип провайдера API.
    /// </summary>
    public ProviderType Provider 
    { 
        get; 
        set; 
    } = ProviderType.OpenAiCompatible;

    /// <summary>
    /// Базовый URL API-шлюза. По умолчанию DeepSeek.
    /// </summary>
    public string BaseUrl 
    { 
        get; 
        set; 
    } = ApiConstants.DefaultOpenAiUrl;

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

    /// <summary>
    /// Технический идентификатор выбранной модели.
    /// </summary>
    public string SelectedModel 
    { 
        get; 
        set; 
    } = ApiConstants.DefaultOpenAiModel;
}
