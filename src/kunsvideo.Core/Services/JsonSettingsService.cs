using System.Text.Json;
using kunsvideo.Core.Abstractions;
using kunsvideo.Core.Models;
using Serilog;

namespace kunsvideo.Core.Services;

/// <summary>
/// Stores application settings as indented JSON under %AppData%\kunsvideo\settings.json.
/// </summary>
public sealed class JsonSettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsFilePath;
    private readonly ILogger _logger = Log.ForContext<JsonSettingsService>();

    public JsonSettingsService()
        : this(GetDefaultSettingsPath())
    {
    }

    public JsonSettingsService(string settingsFilePath)
    {
        if (string.IsNullOrWhiteSpace(settingsFilePath))
        {
            throw new ArgumentException("Settings file path cannot be empty.", nameof(settingsFilePath));
        }

        _settingsFilePath = settingsFilePath;
    }

    public static string GetDefaultSettingsPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "kunsvideo", "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsFilePath))
            {
                return new AppSettings();
            }

            var json = File.ReadAllText(_settingsFilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            if (settings is null)
            {
                _logger.Warning("Settings file at {Path} deserialized to null; using defaults.", _settingsFilePath);
                return new AppSettings();
            }

            if (string.IsNullOrWhiteSpace(settings.OutputFolder))
            {
                settings.OutputFolder = AppSettings.GetDefaultOutputFolder();
            }

            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.Warning(ex, "Failed to read settings from {Path}; falling back to defaults.", _settingsFilePath);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var directory = Path.GetDirectoryName(_settingsFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        File.WriteAllText(_settingsFilePath, json);
    }
}
