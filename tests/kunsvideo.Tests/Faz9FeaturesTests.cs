using System.Diagnostics;
using kunsvideo.App.ViewModels;
using kunsvideo.Core.Abstractions;
using kunsvideo.Core.Models;
using kunsvideo.Core.Services;

namespace kunsvideo.Tests;

public sealed class Faz9FeaturesTests : IDisposable
{
    private readonly string _tempDirectory;

    public Faz9FeaturesTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"kunsvideo_faz9_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public void AutoStop_WhenElapsedReachesConfiguredMinutes_StopsRecording()
    {
        var recorder = new StubRecorderService();
        var settings = new StubSettingsService();

        using var vm = new MainViewModel(recorder, settings, a => a(), mediaFoundationCheck: () => true);
        recorder.RaiseStatusChanged(RecordingState.Recording);

        vm.AutoStopMinutes = 0;
        vm.CheckAutoStop(TimeSpan.FromMinutes(10));
        Assert.Equal(0, recorder.StopCalls);

        vm.AutoStopMinutes = 5;
        vm.CheckAutoStop(TimeSpan.FromMinutes(4.5));
        Assert.Equal(0, recorder.StopCalls);

        vm.CheckAutoStop(TimeSpan.FromMinutes(5));
        Assert.Equal(1, recorder.StopCalls);
    }

    [Fact]
    public void Schedule_ValidatesFormatAndTogglesScheduledState()
    {
        var recorder = new StubRecorderService();
        var settings = new StubSettingsService();

        using var vm = new MainViewModel(recorder, settings, a => a(), mediaFoundationCheck: () => true);

        vm.ScheduledStartTimeText = "abc";
        vm.SetScheduleCommand.Execute(null);
        Assert.False(vm.HasScheduledStart);
        Assert.NotNull(vm.ErrorMessage);

        vm.ScheduledStartTimeText = "23:59";
        vm.SetScheduleCommand.Execute(null);
        Assert.True(vm.HasScheduledStart);
        Assert.Null(vm.ErrorMessage);
        Assert.Contains("23:59", vm.ScheduleStatusText);

        vm.CancelScheduleCommand.Execute(null);
        Assert.False(vm.HasScheduledStart);
        Assert.Equal(string.Empty, vm.ScheduleStatusText);
    }

    [Fact]
    public async Task FfmpegPostProcessor_WhenFfmpegMissing_ReportsUnavailableAndThrowsFriendlyError()
    {
        var processor = new FfmpegMediaPostProcessor(ffmpegExecutablePath: null);
        Assert.False(processor.IsFfmpegAvailable);

        var sourceMp4 = Path.Combine(_tempDirectory, "dummy.mp4");
        await File.WriteAllBytesAsync(sourceMp4, [0x00]);
        var trimmedMp4 = Path.Combine(_tempDirectory, "trimmed.mp4");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            processor.TrimAsync(sourceMp4, trimmedMp4, TimeSpan.Zero, TimeSpan.FromSeconds(1)));
        Assert.Contains("FFmpeg", ex.Message);
    }

    [Fact]
    public async Task FfmpegPostProcessor_TrimAndExportGif_ProduceValidOutputs()
    {
        var processor = new FfmpegMediaPostProcessor();
        if (!processor.IsFfmpegAvailable)
        {
            // CI runners without preinstalled ffmpeg skip the live CLI integration portion.
            return;
        }

        var sourceMp4 = Path.Combine(_tempDirectory, "source.mp4");
        await CreateSampleMp4Async(sourceMp4);
        Assert.True(File.Exists(sourceMp4));

        var trimmedMp4 = Path.Combine(_tempDirectory, "trimmed.mp4");
        await processor.TrimAsync(sourceMp4, trimmedMp4, TimeSpan.Zero, TimeSpan.FromSeconds(1));
        Assert.True(File.Exists(trimmedMp4));
        Assert.True(new FileInfo(trimmedMp4).Length > 0);

        var exportedGif = Path.Combine(_tempDirectory, "export.gif");
        await processor.ExportGifAsync(sourceMp4, exportedGif, TimeSpan.Zero, TimeSpan.FromSeconds(1), fps: 10, width: 320);
        Assert.True(File.Exists(exportedGif));
        Assert.True(new FileInfo(exportedGif).Length > 0);
    }

    private static async Task CreateSampleMp4Async(string outputPath)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "ffmpeg.exe",
                Arguments = $"-nostdin -loglevel error -y -f lavfi -i testsrc=duration=2:size=320x240:rate=15 -c:v libx264 -pix_fmt yuv420p \"{outputPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            }
        };

        process.Start();
        var stderrTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var stderr = await stderrTask;
        Assert.True(process.ExitCode == 0, $"ffmpeg failed: {stderr}");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private sealed class StubRecorderService : IRecorderService
    {
        public RecordingState CurrentState { get; private set; } = RecordingState.Idle;
        public int StopCalls { get; private set; }

        public event EventHandler<RecordingCompletedEventArgs>? RecordingCompleted;
        public event EventHandler<RecordingFailedEventArgs>? RecordingFailed;
        public event EventHandler<RecordingStatusChangedEventArgs>? StatusChanged;
        public event EventHandler<AudioLevelEventArgs>? MicrophoneLevelChanged;

        public IReadOnlyList<DisplayInfo> GetDisplays() =>
            [new DisplayInfo(@"\\.\DISPLAY1", "Display", true, 0, 0, 1920, 1080)];

        public IReadOnlyList<WindowInfo> GetWindows() => Array.Empty<WindowInfo>();
        public IReadOnlyList<CameraInfo> GetVideoCaptureDevices() => Array.Empty<CameraInfo>();
        public IReadOnlyList<AudioDeviceInfo> GetInputAudioDevices() => Array.Empty<AudioDeviceInfo>();
        public IReadOnlyList<AudioDeviceInfo> GetOutputAudioDevices() => Array.Empty<AudioDeviceInfo>();

        public void Start(RecordingRequest request)
        {
            _ = RecordingCompleted;
            _ = RecordingFailed;
            _ = MicrophoneLevelChanged;
        }

        public void Pause() { }
        public void Resume() { }
        public void Stop() => StopCalls++;

        public void RaiseStatusChanged(RecordingState state)
        {
            CurrentState = state;
            StatusChanged?.Invoke(this, new RecordingStatusChangedEventArgs(state));
        }

        public void Dispose() { }
    }

    private sealed class StubSettingsService : ISettingsService
    {
        private AppSettings _current = new() { OutputFolder = Path.GetTempPath() };
        public AppSettings Load() => _current;
        public void Save(AppSettings settings) => _current = settings;
    }
}
