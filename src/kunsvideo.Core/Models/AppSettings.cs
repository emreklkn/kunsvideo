namespace kunsvideo.Core.Models;

/// <summary>
/// User preferences persisted locally in JSON under %AppData%\kunsvideo.
/// </summary>
public sealed class AppSettings
{
    public string OutputFolder { get; set; } = GetDefaultOutputFolder();
    public CaptureSourceType SourceType { get; set; } = CaptureSourceType.Monitor;
    public string? SelectedDisplayDeviceName { get; set; }
    public bool RecordSystemAudio { get; set; } = true;
    public bool RecordMicrophone { get; set; }
    public string? SelectedMicrophoneDeviceName { get; set; }
    public int Framerate { get; set; } = 30;
    public int BitrateKbps { get; set; } = 8000;
    public VideoCodec Codec { get; set; } = VideoCodec.H264;
    public bool HardwareEncoding { get; set; } = true;
    public bool ShowCursor { get; set; } = true;
    public float SystemAudioVolume { get; set; } = 1.0f;
    public float MicrophoneVolume { get; set; } = 0.85f;
    public bool ForceMicrophoneMono { get; set; } = true;
    public int AudioBitrateKbps { get; set; } = 192;

    public bool EnableWebcamOverlay { get; set; }
    public string? SelectedCameraDeviceName { get; set; }
    public WebcamPosition WebcamPosition { get; set; } = WebcamPosition.BottomRight;
    public int WebcamWidthPx { get; set; } = 320;

    public bool EnableCountdown { get; set; } = true;
    public bool MinimizeToTray { get; set; } = true;
    public AppTheme Theme { get; set; } = AppTheme.Light;
    public AppLanguage Language { get; set; } = AppLanguage.Tr;
    public int AutoStopMinutes { get; set; }
    public List<string> RecentRecordings { get; set; } = new();

    public static string GetDefaultOutputFolder()
    {
        var videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        if (string.IsNullOrWhiteSpace(videos))
        {
            videos = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        return Path.Combine(videos, "kunsvideo");
    }

    public static string GetFallbackOutputFolder()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "kunsvideo", "Recordings");
    }
}
