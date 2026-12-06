namespace kunsvideo.Core.Models;

/// <summary>
/// Describes a physical display monitor available for capture.
/// </summary>
public sealed record DisplayInfo(
    string DeviceName,
    string FriendlyName,
    bool IsPrimary,
    int Left,
    int Top,
    int Width,
    int Height)
{
    public string DisplayLabel =>
        $"{FriendlyName} ({Width}x{Height}){(IsPrimary ? " - Ana" : string.Empty)}";
}
