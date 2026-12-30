using System.Text.Json.Serialization;

namespace AiChatDesktop.Models.Dto.Updates;

/// <summary>
/// DTO файла GitHub Release.
/// </summary>
public sealed class GitHubAsset
{
    #region Properties
    /// <summary>
    /// Имя файла.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name
    {
        get;
        set;
    }

    /// <summary>
    /// Адрес скачивания файла.
    /// </summary>
    [JsonPropertyName("browser_download_url")]
    public string? BrowserDownloadUrl
    {
        get;
        set;
    }

    /// <summary>
    /// Размер файла в байтах.
    /// </summary>
    [JsonPropertyName("size")]
    public long Size
    {
        get;
        set;
    }

    /// <summary>
    /// Контрольная сумма файла.
    /// </summary>
    [JsonPropertyName("digest")]
    public string? Digest
    {
        get;
        set;
    }
    #endregion
}
