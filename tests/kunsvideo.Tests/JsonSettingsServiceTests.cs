using kunsvideo.Core.Models;
using kunsvideo.Core.Services;

namespace kunsvideo.Tests;

public sealed class JsonSettingsServiceTests : IDisposable
{
    private readonly string _tempDirectory;

    public JsonSettingsServiceTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"kunsvideo_tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public void Load_WhenFileDoesNotExist_ReturnsDefaults()
    {
        var path = Path.Combine(_tempDirectory, "missing.json");
        var service = new JsonSettingsService(path);

        var settings = service.Load();

        Assert.Equal(AppSettings.GetDefaultOutputFolder(), settings.OutputFolder);
        Assert.Equal(CaptureSourceType.Monitor, settings.SourceType);
        Assert.Null(settings.SelectedDisplayDeviceName);
        Assert.False(settings.EnableWebcamOverlay);
        Assert.Null(settings.SelectedCameraDeviceName);
        Assert.Equal(WebcamPosition.BottomRight, settings.WebcamPosition);
        Assert.Equal(320, settings.WebcamWidthPx);
        Assert.True(settings.RecordSystemAudio);
        Assert.False(settings.RecordMicrophone);
        Assert.Null(settings.SelectedMicrophoneDeviceName);
        Assert.Equal(30, settings.Framerate);
        Assert.Equal(8000, settings.BitrateKbps);
        Assert.Equal(VideoCodec.H264, settings.Codec);
        Assert.True(settings.HardwareEncoding);
        Assert.True(settings.ShowCursor);
        Assert.Equal(1.0f, settings.SystemAudioVolume);
        Assert.Equal(0.85f, settings.MicrophoneVolume);
        Assert.True(settings.ForceMicrophoneMono);
        Assert.Equal(192, settings.AudioBitrateKbps);
        Assert.True(settings.EnableCountdown);
        Assert.True(settings.MinimizeToTray);
        Assert.Equal(AppTheme.Light, settings.Theme);
        Assert.Equal(AppLanguage.Tr, settings.Language);
        Assert.Empty(settings.RecentRecordings);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllFields()
    {
        var path = Path.Combine(_tempDirectory, "nested", "settings.json");
        var service = new JsonSettingsService(path);

        var expected = new AppSettings
        {
            OutputFolder = @"C:\Recordings\Test",
            SourceType = CaptureSourceType.Region,
            SelectedDisplayDeviceName = @"\\.\DISPLAY2",
            EnableWebcamOverlay = true,
            SelectedCameraDeviceName = "cam-usb-1",
            WebcamPosition = WebcamPosition.TopLeft,
            WebcamWidthPx = 420,
            RecordSystemAudio = false,
            RecordMicrophone = true,
            SelectedMicrophoneDeviceName = "mic-device-1",
            Framerate = 60,
            BitrateKbps = 16000,
            Codec = VideoCodec.Hevc,
            HardwareEncoding = false,
            ShowCursor = false,
            SystemAudioVolume = 0.7f,
            MicrophoneVolume = 1.25f,
            ForceMicrophoneMono = false,
            AudioBitrateKbps = 160,
            EnableCountdown = false,
            MinimizeToTray = false,
            Theme = AppTheme.Dark,
            Language = AppLanguage.En,
            RecentRecordings = [@"C:\Recordings\a.mp4", @"C:\Recordings\b.mp4"]
        };

        service.Save(expected);
        var actual = service.Load();

        Assert.Equal(expected.OutputFolder, actual.OutputFolder);
        Assert.Equal(expected.SourceType, actual.SourceType);
        Assert.Equal(expected.SelectedDisplayDeviceName, actual.SelectedDisplayDeviceName);
        Assert.Equal(expected.EnableWebcamOverlay, actual.EnableWebcamOverlay);
        Assert.Equal(expected.SelectedCameraDeviceName, actual.SelectedCameraDeviceName);
        Assert.Equal(expected.WebcamPosition, actual.WebcamPosition);
        Assert.Equal(expected.WebcamWidthPx, actual.WebcamWidthPx);
        Assert.Equal(expected.RecordSystemAudio, actual.RecordSystemAudio);
        Assert.Equal(expected.RecordMicrophone, actual.RecordMicrophone);
        Assert.Equal(expected.SelectedMicrophoneDeviceName, actual.SelectedMicrophoneDeviceName);
        Assert.Equal(expected.Framerate, actual.Framerate);
        Assert.Equal(expected.BitrateKbps, actual.BitrateKbps);
        Assert.Equal(expected.Codec, actual.Codec);
        Assert.Equal(expected.HardwareEncoding, actual.HardwareEncoding);
        Assert.Equal(expected.ShowCursor, actual.ShowCursor);
        Assert.Equal(expected.SystemAudioVolume, actual.SystemAudioVolume);
        Assert.Equal(expected.MicrophoneVolume, actual.MicrophoneVolume);
        Assert.Equal(expected.ForceMicrophoneMono, actual.ForceMicrophoneMono);
        Assert.Equal(expected.AudioBitrateKbps, actual.AudioBitrateKbps);
        Assert.Equal(expected.EnableCountdown, actual.EnableCountdown);
        Assert.Equal(expected.MinimizeToTray, actual.MinimizeToTray);
        Assert.Equal(expected.Theme, actual.Theme);
        Assert.Equal(expected.Language, actual.Language);
        Assert.Equal(expected.RecentRecordings, actual.RecentRecordings);
    }

    [Fact]
    public void Load_WhenJsonIsCorrupted_FallsBackToDefaults()
    {
        var path = Path.Combine(_tempDirectory, "corrupt.json");
        File.WriteAllText(path, "{ this is not valid json !!!");
        var service = new JsonSettingsService(path);

        var settings = service.Load();

        Assert.Equal(AppSettings.GetDefaultOutputFolder(), settings.OutputFolder);
        Assert.True(settings.RecordSystemAudio);
        Assert.False(settings.RecordMicrophone);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
