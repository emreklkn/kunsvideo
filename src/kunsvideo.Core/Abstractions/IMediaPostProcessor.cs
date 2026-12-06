namespace kunsvideo.Core.Abstractions;

/// <summary>
/// Provides post-recording media operations such as MP4 trimming and GIF export.
/// </summary>
public interface IMediaPostProcessor
{
    bool IsFfmpegAvailable { get; }

    Task<string> TrimAsync(
        string inputPath,
        string outputPath,
        TimeSpan start,
        TimeSpan end,
        CancellationToken cancellationToken = default);

    Task<string> ExportGifAsync(
        string inputPath,
        string outputPath,
        TimeSpan? start = null,
        TimeSpan? end = null,
        int fps = 12,
        int width = 720,
        CancellationToken cancellationToken = default);
}
