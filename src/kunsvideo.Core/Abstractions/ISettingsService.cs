using kunsvideo.Core.Models;

namespace kunsvideo.Core.Abstractions;

/// <summary>
/// Persists and loads local application settings.
/// </summary>
public interface ISettingsService
{
    AppSettings Load();
    void Save(AppSettings settings);
}
