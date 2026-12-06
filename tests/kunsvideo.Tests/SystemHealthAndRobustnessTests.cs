using kunsvideo.App.ViewModels;
using kunsvideo.Core.Abstractions;
using kunsvideo.Core.Models;
using kunsvideo.Core.Services;

namespace kunsvideo.Tests;

public sealed class SystemHealthAndRobustnessTests
{
    [Fact]
    public void CheckMediaFoundation_OnStandardWindows_ReturnsTrue()
    {
        var result = SystemHealthService.CheckMediaFoundation();

        Assert.True(result.IsMediaFoundationAvailable);
        Assert.Null(result.WarningMessage);
    }

    [Fact]
    public void MainViewModel_WhenMediaFoundationMissing_SetsWarningMessage()
    {
        var recorder = new StubRecorderService();
        var settings = new StubSettingsService();

        using var vm = new MainViewModel(
            recorder,
            settings,
            uiDispatcher: a => a(),
            mediaFoundationCheck: () => false);

        Assert.NotNull(vm.ErrorMessage);
        Assert.Contains("Media Feature Pack", vm.ErrorMessage);
    }

    [Fact]
    public void MainViewModel_WhenDiskSpaceDropsBelowMinimumDuringRecording_StopsAutomatically()
    {
        var recorder = new StubRecorderService();
        var settings = new StubSettingsService();
        var freeSpace = 500L * 1024 * 1024;

        using var vm = new MainViewModel(
            recorder,
            settings,
            uiDispatcher: a => a(),
            mediaFoundationCheck: () => true,
            freeSpaceProvider: _ => freeSpace);

        recorder.RaiseStatusChanged(RecordingState.Recording);
        vm.CheckRecordingDiskSpace();
        Assert.Equal(0, recorder.StopCalls);

        freeSpace = 20L * 1024 * 1024; // 20 MB < 100 MB minimum
        vm.CheckRecordingDiskSpace();

        Assert.Equal(1, recorder.StopCalls);
        Assert.NotNull(vm.ErrorMessage);
        Assert.Contains("100 MB", vm.ErrorMessage);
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
