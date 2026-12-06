namespace kunsvideo.Core.Models;

/// <summary>
/// Defines a rectangular screen region in physical pixels relative to the target display.
/// </summary>
public sealed record CaptureRegion(int Left, int Top, int Width, int Height);
