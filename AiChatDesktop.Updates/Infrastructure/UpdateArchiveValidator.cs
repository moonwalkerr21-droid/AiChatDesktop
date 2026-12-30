using AiChatDesktop.Core.Interfaces.Updates;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;

namespace AiChatDesktop.Updates.Infrastructure;

/// <summary>
/// Проверяет архив обновления и безопасно подготавливает его содержимое.
/// </summary>
public sealed class UpdateArchiveValidator : IUpdateArchiveValidator
{
    #region Data
    private readonly ILogger<UpdateArchiveValidator> _logger;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует валидатор архивов обновлений.
    /// </summary>
    /// <param name="logger">Логгер.</param>
    public UpdateArchiveValidator(
        ILogger<UpdateArchiveValidator> logger)
    {
        _logger = logger;
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public void ExtractAndPrepare(
        string zipPath,
        string stagingDirectory)
    {
        ExtractValidatedArchive(zipPath, stagingDirectory);
        NormalizeStagingDirectory(stagingDirectory);

        var stagedExe = Path.Combine(
            stagingDirectory,
            "AiChatDesktop.exe");

        if (!File.Exists(stagedExe))
        {
            throw new InvalidOperationException(
                "После распаковки AiChatDesktop.exe не найден в корне staging.");
        }

        var fileVersion = FileVersionInfo.GetVersionInfo(stagedExe);

        _logger.LogInformation(
            "Подготовлен файл обновления: FileVersion={FileVersion}, ProductVersion={ProductVersion}.",
            fileVersion.FileVersion,
            fileVersion.ProductVersion);

        var archiveSettings = Path.Combine(
            stagingDirectory,
            UpdateConstants.SettingsFileName);

        var templateSettings = Path.Combine(
            stagingDirectory,
            UpdateConstants.SettingsTemplateFileName);

        if (File.Exists(archiveSettings))
        {
            if (File.Exists(templateSettings))
            {
                File.Delete(templateSettings);
            }

            File.Move(
                archiveSettings,
                templateSettings);
        }
    }
    #endregion

    #region Private
    /// <summary>
    /// Проверяет пути, размеры и атрибуты файлов ZIP-архива перед распаковкой.
    /// </summary>
    private static void ExtractValidatedArchive(
        string zipPath,
        string stagingDirectory)
    {
        Directory.CreateDirectory(stagingDirectory);

        var stagingRoot = Path.GetFullPath(stagingDirectory)
            .TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);

        var stagingPrefix = stagingRoot + Path.DirectorySeparatorChar;

        var seenEntries = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        long totalExpandedBytes = 0;

        using var archive = ZipFile.OpenRead(zipPath);

        if (archive.Entries.Count == 0
            || archive.Entries.Count > UpdateConstants.MaxUpdateArchiveEntries)
        {
            throw new InvalidDataException(
                "Количество файлов в архиве обновления недопустимо.");
        }

        foreach (var entry in archive.Entries)
        {
            var normalizedName = entry.FullName.Replace('\\', '/');

            if (string.IsNullOrWhiteSpace(normalizedName)
                || normalizedName.StartsWith("/", StringComparison.Ordinal)
                || Path.IsPathRooted(normalizedName)
                || normalizedName.Contains(':'))
            {
                throw new InvalidDataException(
                    $"В архиве обнаружен недопустимый путь: {entry.FullName}");
            }

            var pathWithoutTrailingSlash = normalizedName.EndsWith(
                "/",
                StringComparison.Ordinal)
                ? normalizedName[..^1]
                : normalizedName;

            var segments = pathWithoutTrailingSlash.Split('/');

            if (segments.Length == 0
                || segments.Any(segment =>
                    string.IsNullOrWhiteSpace(segment)
                    || segment is "." or ".."
                    || segment.EndsWith(' ')
                    || segment.EndsWith('.'))
                || segments.Any(IsWindowsReservedPathSegment))
            {
                throw new InvalidDataException(
                    $"В архиве обнаружен небезопасный путь: {entry.FullName}");
            }

            var entryKey = normalizedName.TrimEnd('/');

            if (!seenEntries.Add(entryKey))
            {
                throw new InvalidDataException(
                    $"В архиве повторяется путь: {entry.FullName}");
            }

            var destinationPath = Path.GetFullPath(Path.Combine(
                stagingRoot,
                normalizedName.Replace(
                    '/',
                    Path.DirectorySeparatorChar)));

            if (!destinationPath.StartsWith(
                stagingPrefix,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    $"Путь архива выходит за каталог staging: {entry.FullName}");
            }

            var unixFileType = (entry.ExternalAttributes >> 16) & 0xF000;
            var windowsAttributes = (FileAttributes)(entry.ExternalAttributes & 0xFFFF);

            if (unixFileType == 0xA000
                || (windowsAttributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException(
                    $"Символьные ссылки в обновлении не поддерживаются: {entry.FullName}");
            }

            var isDirectory = normalizedName.EndsWith(
                "/",
                StringComparison.Ordinal);

            if (!isDirectory)
            {
                if (entry.Length < 0
                    || entry.Length > UpdateConstants.MaxUpdateArchiveBytes)
                {
                    throw new InvalidDataException(
                        $"Размер файла в архиве недопустим: {entry.FullName}");
                }

                totalExpandedBytes = checked(
                    totalExpandedBytes + entry.Length);

                if (totalExpandedBytes > UpdateConstants.MaxExtractedUpdateBytes)
                {
                    throw new InvalidDataException(
                        "Распакованный размер обновления превышает допустимый предел.");
                }
            }
        }

        archive.ExtractToDirectory(
            stagingDirectory,
            overwriteFiles: false);
    }

    /// <summary>
    /// Проверяет, не является ли сегмент пути зарезервированным именем Windows.
    /// </summary>
    private static bool IsWindowsReservedPathSegment(string segment)
    {
        var nameWithoutExtension = segment
            .Split('.', 2)[0]
            .TrimEnd(' ', '.');

        if (nameWithoutExtension.Equals("CON", StringComparison.OrdinalIgnoreCase)
            || nameWithoutExtension.Equals("PRN", StringComparison.OrdinalIgnoreCase)
            || nameWithoutExtension.Equals("AUX", StringComparison.OrdinalIgnoreCase)
            || nameWithoutExtension.Equals("NUL", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (nameWithoutExtension.Length == 4
            && (nameWithoutExtension.StartsWith(
                    "COM",
                    StringComparison.OrdinalIgnoreCase)
                || nameWithoutExtension.StartsWith(
                    "LPT",
                    StringComparison.OrdinalIgnoreCase))
            && nameWithoutExtension[3] is >= '1' and <= '9')
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Перемещает содержимое вложенной папки архива в корень staging.
    /// </summary>
    private void NormalizeStagingDirectory(string stagingDirectory)
    {
        var exePath = Directory.GetFiles(
                stagingDirectory,
                "AiChatDesktop.exe",
                SearchOption.AllDirectories)
            .FirstOrDefault();

        if (exePath is null)
        {
            throw new InvalidOperationException(
                "В архиве обновления не найден AiChatDesktop.exe.");
        }

        var exeDirectory = Path.GetDirectoryName(exePath)!;

        var stagingFull = Path.GetFullPath(stagingDirectory)
            .TrimEnd(Path.DirectorySeparatorChar);

        var exeDirectoryFull = Path.GetFullPath(exeDirectory)
            .TrimEnd(Path.DirectorySeparatorChar);

        if (string.Equals(
            stagingFull,
            exeDirectoryFull,
            StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _logger.LogInformation(
            "Обнаружена вложенная папка в архиве: {Directory}. Поднимаем содержимое в корень staging.",
            exeDirectory);

        foreach (var entry in Directory.GetFileSystemEntries(exeDirectory))
        {
            var name = Path.GetFileName(entry);
            var destination = Path.Combine(stagingDirectory, name);

            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }
            else if (File.Exists(destination))
            {
                File.Delete(destination);
            }

            if (Directory.Exists(entry))
            {
                Directory.Move(entry, destination);
            }
            else
            {
                File.Move(entry, destination);
            }
        }

        var current = exeDirectory;

        while (!string.Equals(
            Path.GetFullPath(current).TrimEnd(Path.DirectorySeparatorChar),
            stagingFull,
            StringComparison.OrdinalIgnoreCase))
        {
            if (Directory.Exists(current)
                && !Directory.EnumerateFileSystemEntries(current).Any())
            {
                var parent = Path.GetDirectoryName(current);

                Directory.Delete(current);

                if (parent is null)
                {
                    break;
                }

                current = parent;
            }
            else
            {
                break;
            }
        }

        if (!File.Exists(Path.Combine(
            stagingDirectory,
            "AiChatDesktop.exe")))
        {
            throw new InvalidOperationException(
                "После нормализации AiChatDesktop.exe не оказался в корне staging.");
        }
    }
    #endregion
}