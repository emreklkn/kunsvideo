namespace kunsvideo.Core.Models;

/// <summary>
/// Parameters required to start a screen recording session.
/// </summary>
public sealed class RecordingRequest
{
    public required string OutputFilePath { get; init; }
    public CaptureSourceType SourceType { get; init; } = CaptureSourceType.Monitor;
    public string? DisplayDeviceName { get; init; }
    public nint? WindowHandle { get; init; }
    public CaptureRegion? Region { get; init; }
    public bool RecordSystemAudio { get; init; } = true;
    public bool RecordMicrophone { get; init; }
    public string? MicrophoneDeviceName { get; init; }
    public string? OutputDeviceName { get; init; }
    public int Framerate { get; init; } = 30;
    public int BitrateKbps { get; init; } = 8000;
    public VideoCodec Codec { get; init; } = VideoCodec.H264;
    public bool HardwareEncoding { get; init; } = true;
    public bool ShowCursor { get; init; } = true;
    public float SystemAudioVolume { get; init; } = 1.0f;
    public float MicrophoneVolume { get; init; } = 0.85f;
    public bool ForceMicrophoneMono { get; init; } = true;
    public int AudioBitrateKbps { get; init; } = 192;

    public bool EnableWebcamOverlay { get; init; }
    public string? CameraDeviceName { get; init; }
    public WebcamPosition WebcamPosition { get; init; } = WebcamPosition.BottomRight;
    public int WebcamWidthPx { get; init; } = 320;
}
