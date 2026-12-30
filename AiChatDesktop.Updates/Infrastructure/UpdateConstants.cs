using System.IO;

namespace AiChatDesktop.Updates.Infrastructure;

/// <summary>
/// Содержит общие константы и проверки для механизма обновлений.
/// </summary>
public static class UpdateConstants
{
    #region Data
    public const string Owner = "moonwalkerr21-droid";
    public const string Repository = "AiChatDesktop";

    public const string PendingMarkerFileName = "pending_update.json";
    public const string SettingsFileName = "settings.json";
    public const string SettingsTemplateFileName = "settings.template.json";

    public const long MaxUpdateArchiveBytes = 512L * 1024 * 1024;
    public const long MaxExtractedUpdateBytes = 1024L * 1024 * 1024;

    public const int MaxUpdateArchiveEntries = 10_000;
    #endregion

    #region Public
    /// <summary>
    /// Проверяет допустимость имени файла релиза.
    /// </summary>
    public static bool IsSafeAssetName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name)
            && name is not "." and not ".."
            && string.Equals(name, Path.GetFileName(name), StringComparison.Ordinal)
            && !name.Contains(Path.DirectorySeparatorChar)
            && !name.Contains(Path.AltDirectorySeparatorChar)
            && !name.Any(char.IsControl)
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }

    /// <summary>
    /// Проверяет формат SHA-256 digest GitHub Releases.
    /// </summary>
    public static bool HasValidSha256Digest(string? digest)
    {
        if (digest is null
            || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var hash = digest["sha256:".Length..];

        return hash.Length == 64
            && hash.All(Uri.IsHexDigit);
    }

    /// <summary>
    /// Проверяет, что URL загрузки ведёт к релизу нужного GitHub-репозитория.
    /// </summary>
    public static bool IsTrustedDownloadUrl(string? value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            && uri.AbsolutePath.StartsWith(
                $"/{Owner}/{Repository}/releases/download/",
                StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Форматирует версию приложения без дополнительного номера сборки.
    /// </summary>
    public static string FormatVersion(Version version)
    {
        return version.Build >= 0
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : $"{version.Major}.{version.Minor}";
    }
    #endregion
}