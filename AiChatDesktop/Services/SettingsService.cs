using AiChatDesktop.Models;
using AiChatDesktop.Models.Exceptions;
using AiChatDesktop.Services.Interfaces;
using System.IO;
using System.Text.Json;

namespace AiChatDesktop.Services;

/// <summary>
/// Реализация <see cref="ISettingsService"/>.
/// </summary>
public class SettingsService : ISettingsService
{
    private const string SettingsFileName = "settings.json";
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };
    private readonly string _settingsPath;

    /// <summary>
    /// Определяет путь к settings.json рядом с исполняемым файлом.
    /// </summary>
    public SettingsService()
    {
        _settingsPath = Path.Combine(AppContext.BaseDirectory, SettingsFileName);
    }

    /// <inheritdoc />
    public AppSettings Load()
    {
        if (!File.Exists(_settingsPath))
            return new AppSettings();

        try
        {
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            throw new StorageException("Не удалось загрузить настройки из settings.json.", ex);
        }
    }

    /// <inheritdoc />
    public void Save(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, SerializerOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception ex)
        {
            throw new StorageException("Не удалось сохранить настройки в settings.json.", ex);
        }
    }
}
