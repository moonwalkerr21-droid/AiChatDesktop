using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.Updates;

/// <summary>
/// DTO релиза GitHub Releases.
/// </summary>
public sealed class GitHubRelease
{
    #region Properties
    /// <summary>
    /// Идентификатор версии релиза.
    /// </summary>
    [JsonPropertyName("tag_name")]
    public string? TagName
    {
        get;
        set;
    }

    /// <summary>
    /// Заголовок релиза.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name
    {
        get;
        set;
    }

    /// <summary>
    /// Описание изменений релиза.
    /// </summary>
    [JsonPropertyName("body")]
    public string? Body
    {
        get;
        set;
    }

    /// <summary>
    /// Список файлов релиза.
    /// </summary>
    [JsonPropertyName("assets")]
    public List<GitHubAsset>? Assets
    {
        get;
        set;
    }
    #endregion
}
