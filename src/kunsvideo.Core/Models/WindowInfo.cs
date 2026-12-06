namespace kunsvideo.Core.Models;

/// <summary>
/// Describes a top-level window available for single-window capture.
/// </summary>
public sealed record WindowInfo(nint Handle, string Title);
