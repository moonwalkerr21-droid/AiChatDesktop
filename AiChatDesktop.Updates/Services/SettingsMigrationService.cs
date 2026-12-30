using AiChatDesktop.Core.Common;
using AiChatDesktop.Core.Interfaces.Updates;
using AiChatDesktop.Updates.Infrastructure;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AiChatDesktop.Updates.Services;

/// <summary>
/// Обрабатывает миграцию пользовательских настроек после обновления приложения.
/// </summary>
public sealed class SettingsMigrationService : ISettingsMigrationService
{
    #region Data
    private readonly ILogger<SettingsMigrationService> _logger;
    #endregion

    #region .ctor
    /// <summary>
    /// Инициализирует сервис миграции настроек.
    /// </summary>
    public SettingsMigrationService(ILogger<SettingsMigrationService> logger)
    {
        _logger = logger;
    }
    #endregion

    #region Public
    /// <inheritdoc />
    public void ApplyPendingSettingsMerge()
    {
        var appDirectory = GetAppDirectory();

        var markerPath = Path.Combine(
            appDirectory,
            UpdateConstants.PendingMarkerFileName);

        if (!File.Exists(markerPath))
        {
            return;
        }

        var settingsPath = Path.Combine(
            appDirectory,
            UpdateConstants.SettingsFileName);

        var templatePath = Path.Combine(
            appDirectory,
            UpdateConstants.SettingsTemplateFileName);

        try
        {
            var markerJson = JsonNode.Parse(File.ReadAllText(markerPath));
            var keepSettings = markerJson?["keepSettings"]?.GetValue<bool>() ?? true;

            if (!File.Exists(templatePath))
            {
                return;
            }

            if (keepSettings && File.Exists(settingsPath))
            {
                MergeFiles(settingsPath, templatePath, settingsPath);

                _logger.LogInformation("Пользовательские настройки объединены с новым шаблоном.");
            }
            else
            {
                AtomicFile.WriteAllText(
                    settingsPath,
                    File.ReadAllText(templatePath));

                _logger.LogInformation("Пользовательские настройки заменены новым шаблоном.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Не удалось выполнить миграцию пользовательских настроек.");
        }
        finally
        {
            try
            {
                File.Delete(markerPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось удалить маркер миграции настроек.");
            }

            try
            {
                if (File.Exists(templatePath))
                {
                    File.Delete(templatePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось удалить шаблон миграции настроек.");
            }
        }
    }
    #endregion

    #region Private
    /// <summary>
    /// Объединяет пользовательские настройки с новыми значениями шаблона.
    /// </summary>
    private static JsonNode Merge(JsonNode oldSettings, JsonNode templateSettings)
    {
        if (oldSettings is JsonObject oldObject
            && templateSettings is JsonObject templateObject)
        {
            var result = new JsonObject();

            foreach (var pair in oldObject)
            {
                result[pair.Key] = pair.Value?.DeepClone();
            }

            foreach (var pair in templateObject)
            {
                if (!result.ContainsKey(pair.Key))
                {
                    result[pair.Key] = pair.Value?.DeepClone();
                }
                else if (result[pair.Key] is JsonObject oldChild
                    && pair.Value is JsonObject templateChild)
                {
                    result[pair.Key] = Merge(oldChild, templateChild);
                }
            }

            return result;
        }

        return oldSettings.DeepClone();
    }

    /// <summary>
    /// Объединяет два JSON-файла и атомарно записывает результат.
    /// </summary>
    private static void MergeFiles(
        string oldPath,
        string templatePath,
        string outputPath)
    {
        var oldJson = JsonNode.Parse(File.ReadAllText(oldPath))
            ?? throw new InvalidOperationException("Пустой старый settings.json.");

        var templateJson = JsonNode.Parse(File.ReadAllText(templatePath))
            ?? throw new InvalidOperationException("Пустой шаблон settings.json.");

        var merged = Merge(oldJson, templateJson);

        var json = merged.ToJsonString(
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        AtomicFile.WriteAllText(outputPath, json);
    }

    /// <summary>
    /// Возвращает абсолютный путь к каталогу приложения.
    /// </summary>
    private static string GetAppDirectory()
    {
        return AppContext.BaseDirectory.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
    }
    #endregion
}