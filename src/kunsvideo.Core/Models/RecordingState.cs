namespace kunsvideo.Core.Models;

/// <summary>
/// Represents the lifecycle state of the screen recorder.
/// </summary>
public enum RecordingState
{
    Idle,
    Recording,
    Paused,
    Finishing
}
