using kunsvideo.Core.Models;

namespace kunsvideo.Core.Abstractions;

/// <summary>
/// Abstracts the underlying screen recording engine so the UI and tests remain decoupled.
/// </summary>
public interface IRecorderService : IDisposable
{
    RecordingState CurrentState { get; }

    event EventHandler<RecordingCompletedEventArgs>? RecordingCompleted;
    event EventHandler<RecordingFailedEventArgs>? RecordingFailed;
    event EventHandler<RecordingStatusChangedEventArgs>? StatusChanged;
    event EventHandler<AudioLevelEventArgs>? MicrophoneLevelChanged;

    IReadOnlyList<DisplayInfo> GetDisplays();
    IReadOnlyList<WindowInfo> GetWindows();
    IReadOnlyList<CameraInfo> GetVideoCaptureDevices();
    IReadOnlyList<AudioDeviceInfo> GetInputAudioDevices();
    IReadOnlyList<AudioDeviceInfo> GetOutputAudioDevices();

    void Start(RecordingRequest request);
    void Pause();
    void Resume();
    void Stop();
}
