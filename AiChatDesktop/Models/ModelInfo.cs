using AiChatDesktop.Models.Enums;

namespace AiChatDesktop.Models;

/// <summary>
/// Информация о модели.
/// </summary>
public class ModelInfo
{
    /// <summary>
    /// Идентификатор модели.
    /// </summary>
    public string Id
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Отображаемое название модели.
    /// </summary>
    public string DisplayName
    {
        get;
        set;
    } = string.Empty;

    /// <summary>
    /// Провайдер API, к которому относится модель.
    /// </summary>
    public ProviderType Provider
    {
        get;
        set;
    }
}
