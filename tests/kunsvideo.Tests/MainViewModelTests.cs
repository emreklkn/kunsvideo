using kunsvideo.App.ViewModels;
using kunsvideo.Core.Abstractions;
using kunsvideo.Core.Models;

namespace kunsvideo.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private readonly string _tempDirectory;

    public MainViewModelTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"kunsvideo_vm_tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public void InitialState_IsIdleWithExpectedCommandStates()
    {
        var recorder = new FakeRecorderService();
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory });

        using var vm = new MainViewModel(recorder, settings, a => a());

        Assert.Equal(RecordingState.Idle, vm.State);
        Assert.Equal("Hazır", vm.StatusText);
        Assert.Equal("00:00:00", vm.ElapsedTimeText);
        Assert.True(vm.CanStart);
        Assert.False(vm.CanPauseOrResume);
        Assert.False(vm.CanStop);
        Assert.True(vm.CanEditSettings);
        Assert.True(vm.StartRecordingCommand.CanExecute(null));
        Assert.False(vm.PauseResumeRecordingCommand.CanExecute(null));
        Assert.False(vm.StopRecordingCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task StartRecording_PassesExpectedOutputPathAndAudioFlags(bool systemAudio, bool microphone)
    {
        var recorder = new FakeRecorderService(
            inputDevices:
            [
                new AudioDeviceInfo("mic-1", "USB Mic", IsInput: true, IsDefault: true),
                new AudioDeviceInfo("mic-2", "Headset Mic", IsInput: true, IsDefault: false)
            ]);
        var settings = new FakeSettingsService(new AppSettings
        {
            OutputFolder = _tempDirectory,
            RecordSystemAudio = systemAudio,
            RecordMicrophone = microphone,
            SelectedMicrophoneDeviceName = "mic-2",
            EnableCountdown = false
        });

        using var vm = new MainViewModel(recorder, settings, a => a());
        await vm.StartRecordingCommand.ExecuteAsync(null);

        Assert.NotNull(recorder.LastStartRequest);
        Assert.StartsWith(_tempDirectory, recorder.LastStartRequest!.OutputFilePath);
        Assert.EndsWith(".mp4", recorder.LastStartRequest.OutputFilePath);
        Assert.Equal(systemAudio, recorder.LastStartRequest.RecordSystemAudio);
        Assert.Equal(microphone, recorder.LastStartRequest.RecordMicrophone);
        Assert.Equal(microphone ? "mic-2" : null, recorder.LastStartRequest.MicrophoneDeviceName);
    }

    [Fact]
    public async Task WebcamOverlay_ForwardsCameraPositionAndSize()
    {
        var recorder = new FakeRecorderService(
            cameras: [new CameraInfo("cam-1", "HD Webcam")]);
        var settings = new FakeSettingsService(new AppSettings
        {
            OutputFolder = _tempDirectory,
            EnableCountdown = false
        });

        using var vm = new MainViewModel(recorder, settings, a => a());
        vm.EnableWebcamOverlay = true;
        vm.WebcamPosition = WebcamPosition.TopLeft;
        vm.WebcamWidthPx = 420;

        await vm.StartRecordingCommand.ExecuteAsync(null);

        Assert.NotNull(recorder.LastStartRequest);
        Assert.True(recorder.LastStartRequest!.EnableWebcamOverlay);
        Assert.Equal("cam-1", recorder.LastStartRequest.CameraDeviceName);
        Assert.Equal(WebcamPosition.TopLeft, recorder.LastStartRequest.WebcamPosition);
        Assert.Equal(420, recorder.LastStartRequest.WebcamWidthPx);
    }

    [Fact]
    public async Task Countdown_CancellingPreventsStart_CompletingStartsRecording()
    {
        var recorder = new FakeRecorderService();
        var settings = new FakeSettingsService(new AppSettings
        {
            OutputFolder = _tempDirectory,
            EnableCountdown = true
        });

        var shouldProceed = false;
        using var vm = new MainViewModel(recorder, settings, a => a(), () => Task.FromResult(shouldProceed));

        await vm.StartRecordingCommand.ExecuteAsync(null);
        Assert.Null(recorder.LastStartRequest);

        shouldProceed = true;
        await vm.StartRecordingCommand.ExecuteAsync(null);
        Assert.NotNull(recorder.LastStartRequest);
    }

    [Fact]
    public async Task MonitorSelection_ForwardsSelectedDisplayDeviceName()
    {
        var recorder = new FakeRecorderService(
            displays:
            [
                new DisplayInfo(@"\\.\DISPLAY1", "Monitor 1", true, 0, 0, 2560, 1440),
                new DisplayInfo(@"\\.\DISPLAY2", "Monitor 2", false, 2560, 0, 1920, 1080)
            ]);
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory, EnableCountdown = false });

        using var vm = new MainViewModel(recorder, settings, a => a());
        vm.SelectedDisplay = vm.Displays[1];
        await vm.StartRecordingCommand.ExecuteAsync(null);

        Assert.NotNull(recorder.LastStartRequest);
        Assert.Equal(CaptureSourceType.Monitor, recorder.LastStartRequest!.SourceType);
        Assert.Equal(@"\\.\DISPLAY2", recorder.LastStartRequest.DisplayDeviceName);
    }

    [Fact]
    public async Task WindowSelection_ValidatesMissingWindowAndForwardsHandle()
    {
        var recorder = new FakeRecorderService(
            windows: [new WindowInfo(12345, "Visual Studio Code")]);
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory, EnableCountdown = false });

        using var vm = new MainViewModel(recorder, settings, a => a());
        vm.SourceType = CaptureSourceType.Window;
        vm.SelectedWindow = null;

        await vm.StartRecordingCommand.ExecuteAsync(null);
        Assert.Null(recorder.LastStartRequest);
        Assert.NotNull(vm.ErrorMessage);

        vm.SelectedWindow = vm.Windows[0];
        await vm.StartRecordingCommand.ExecuteAsync(null);
        Assert.NotNull(recorder.LastStartRequest);
        Assert.Equal(CaptureSourceType.Window, recorder.LastStartRequest!.SourceType);
        Assert.Equal((nint)12345, recorder.LastStartRequest.WindowHandle);
    }

    [Fact]
    public async Task RegionSelection_ValidatesMissingRegionAndForwardsMonitorAndRegion()
    {
        var recorder = new FakeRecorderService(
            displays: [new DisplayInfo(@"\\.\DISPLAY2", "Monitor 2", false, 2560, 0, 1920, 1080)]);
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory, EnableCountdown = false });

        using var vm = new MainViewModel(recorder, settings, a => a());
        vm.SourceType = CaptureSourceType.Region;

        await vm.StartRecordingCommand.ExecuteAsync(null);
        Assert.Null(recorder.LastStartRequest);
        Assert.NotNull(vm.ErrorMessage);

        var region = new CaptureRegion(100, 120, 800, 600);
        vm.SetRegion(region);
        await vm.StartRecordingCommand.ExecuteAsync(null);

        Assert.NotNull(recorder.LastStartRequest);
        Assert.Equal(CaptureSourceType.Region, recorder.LastStartRequest!.SourceType);
        Assert.Equal(@"\\.\DISPLAY2", recorder.LastStartRequest.DisplayDeviceName);
        Assert.Equal(region, recorder.LastStartRequest.Region);
    }

    [Fact]
    public async Task VideoAndAudioSettings_ForwardCorrectlyToRecordingRequest()
    {
        var recorder = new FakeRecorderService();
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory, EnableCountdown = false });

        using var vm = new MainViewModel(recorder, settings, a => a());
        vm.Framerate = 60;
        vm.BitrateKbps = 12000;
        vm.Codec = VideoCodec.Hevc;
        vm.HardwareEncoding = false;
        vm.ShowCursor = false;
        vm.SystemAudioVolumePercent = 70;
        vm.MicrophoneVolumePercent = 115;
        vm.ForceMicrophoneMono = true;

        await vm.StartRecordingCommand.ExecuteAsync(null);

        var req = recorder.LastStartRequest;
        Assert.NotNull(req);
        Assert.Equal(60, req!.Framerate);
        Assert.Equal(12000, req.BitrateKbps);
        Assert.Equal(VideoCodec.Hevc, req.Codec);
        Assert.False(req.HardwareEncoding);
        Assert.False(req.ShowCursor);
        Assert.Equal(0.70f, req.SystemAudioVolume, precision: 2);
        Assert.Equal(1.15f, req.MicrophoneVolume, precision: 2);
        Assert.True(req.ForceMicrophoneMono);
        Assert.Equal(192, req.AudioBitrateKbps);
    }

    [Fact]
    public async Task ToggleStartStop_StartsWhenIdleAndStopsWhenRecording()
    {
        var recorder = new FakeRecorderService();
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory, EnableCountdown = false });

        using var vm = new MainViewModel(recorder, settings, a => a());
        await vm.ToggleStartStopCommand.ExecuteAsync(null);
        Assert.NotNull(recorder.LastStartRequest);

        recorder.RaiseStatusChanged(RecordingState.Recording);
        await vm.ToggleStartStopCommand.ExecuteAsync(null);
        Assert.Equal(1, recorder.StopCalls);
    }

    [Fact]
    public void StatusChanges_UpdateStateTextAndCommands_AndPauseResumeStopDispatchCorrectly()
    {
        var recorder = new FakeRecorderService();
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory });

        using var vm = new MainViewModel(recorder, settings, a => a());

        recorder.RaiseStatusChanged(RecordingState.Recording);
        Assert.Equal(RecordingState.Recording, vm.State);
        Assert.Equal("Kaydediliyor...", vm.StatusText);
        Assert.Equal("Duraklat", vm.PauseResumeButtonText);
        Assert.False(vm.StartRecordingCommand.CanExecute(null));
        Assert.True(vm.PauseResumeRecordingCommand.CanExecute(null));
        Assert.True(vm.StopRecordingCommand.CanExecute(null));

        vm.PauseResumeRecordingCommand.Execute(null);
        Assert.Equal(1, recorder.PauseCalls);

        recorder.RaiseStatusChanged(RecordingState.Paused);
        Assert.Equal("Duraklatıldı", vm.StatusText);
        Assert.Equal("Devam Et", vm.PauseResumeButtonText);

        vm.PauseResumeRecordingCommand.Execute(null);
        Assert.Equal(1, recorder.ResumeCalls);

        vm.StopRecordingCommand.Execute(null);
        Assert.Equal(1, recorder.StopCalls);
    }

    [Fact]
    public void LanguageSwitching_UpdatesLocalizedDynamicTexts()
    {
        var recorder = new FakeRecorderService();
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory });

        using var vm = new MainViewModel(recorder, settings, a => a());
        Assert.Equal("Hazır", vm.StatusText);

        vm.Language = AppLanguage.En;
        Assert.Equal("Ready", vm.StatusText);
        Assert.Equal("Pause", vm.PauseResumeButtonText);
    }

    [Fact]
    public void MicrophoneLevelChanged_UpdatesMicrophoneLevelPercent()
    {
        var recorder = new FakeRecorderService();
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory });

        using var vm = new MainViewModel(recorder, settings, a => a());
        recorder.RaiseMicrophoneLevel(0.625);

        Assert.Equal(62.5, vm.MicrophoneLevelPercent);
    }

    [Fact]
    public void RecordingCompletedAndFailed_UpdatePathsRecentListAndErrorMessages()
    {
        var recorder = new FakeRecorderService();
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory });

        using var vm = new MainViewModel(recorder, settings, a => a());

        recorder.RaiseFailed("Mikrofon açılamadı");
        Assert.Equal("Mikrofon açılamadı", vm.ErrorMessage);

        for (var i = 1; i <= 12; i++)
        {
            recorder.RaiseCompleted(Path.Combine(_tempDirectory, $"video_{i}.mp4"));
        }

        Assert.Equal(Path.Combine(_tempDirectory, "video_12.mp4"), vm.LastSavedFilePath);
        Assert.Null(vm.ErrorMessage);
        Assert.Equal(10, vm.RecentRecordings.Count);
        Assert.Equal(Path.Combine(_tempDirectory, "video_12.mp4"), vm.RecentRecordings[0]);
        Assert.Equal(10, settings.Current.RecentRecordings.Count);
    }

    [Fact]
    public void ChangingAudioAndFolderSettings_PersistsToSettingsService()
    {
        var recorder = new FakeRecorderService(
            inputDevices:
            [
                new AudioDeviceInfo("mic-1", "Mic 1", IsInput: true, IsDefault: true),
                new AudioDeviceInfo("mic-2", "Mic 2", IsInput: true, IsDefault: false)
            ]);
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory });

        using var vm = new MainViewModel(recorder, settings, a => a());
        var initialSaveCount = settings.SaveCount;

        var newFolder = Path.Combine(_tempDirectory, "sub");
        vm.SetOutputFolder(newFolder);
        vm.RecordSystemAudio = false;
        vm.RecordMicrophone = true;
        vm.SelectedMicrophone = vm.Microphones.First(m => m.DeviceName == "mic-2");

        Assert.True(settings.SaveCount >= initialSaveCount + 4);
        Assert.Equal(newFolder, settings.Current.OutputFolder);
        Assert.False(settings.Current.RecordSystemAudio);
        Assert.True(settings.Current.RecordMicrophone);
        Assert.Equal("mic-2", settings.Current.SelectedMicrophoneDeviceName);
    }

    [Fact]
    public async Task StartRecording_WhenRecorderThrowsUnauthorizedAccess_SurfacesFriendlyErrorAndStaysIdle()
    {
        var recorder = new FakeRecorderService
        {
            ExceptionToThrowOnStart = new UnauthorizedAccessException("Çıktı klasörüne yazma izni engellendi.")
        };
        var settings = new FakeSettingsService(new AppSettings { OutputFolder = _tempDirectory, EnableCountdown = false });

        using var vm = new MainViewModel(recorder, settings, a => a());
        await vm.StartRecordingCommand.ExecuteAsync(null);

        Assert.Equal(RecordingState.Idle, vm.State);
        Assert.Contains("Çıktı klasörüne yazma izni engellendi.", vm.ErrorMessage);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private sealed class FakeRecorderService : IRecorderService
    {
        private readonly IReadOnlyList<DisplayInfo> _displays;
        private readonly IReadOnlyList<WindowInfo> _windows;
        private readonly IReadOnlyList<CameraInfo> _cameras;
        private readonly IReadOnlyList<AudioDeviceInfo> _inputDevices;

        public FakeRecorderService(
            IReadOnlyList<AudioDeviceInfo>? inputDevices = null,
            IReadOnlyList<DisplayInfo>? displays = null,
            IReadOnlyList<WindowInfo>? windows = null,
            IReadOnlyList<CameraInfo>? cameras = null)
        {
            _inputDevices = inputDevices ?? Array.Empty<AudioDeviceInfo>();
            _displays = displays ?? [new DisplayInfo(@"\\.\DISPLAY1", "Primary Display", true, 0, 0, 1920, 1080)];
            _windows = windows ?? Array.Empty<WindowInfo>();
            _cameras = cameras ?? Array.Empty<CameraInfo>();
        }

        public RecordingState CurrentState { get; private set; } = RecordingState.Idle;
        public RecordingRequest? LastStartRequest { get; private set; }
        public Exception? ExceptionToThrowOnStart { get; init; }
        public int PauseCalls { get; private set; }
        public int ResumeCalls { get; private set; }
        public int StopCalls { get; private set; }

        public event EventHandler<RecordingCompletedEventArgs>? RecordingCompleted;
        public event EventHandler<RecordingFailedEventArgs>? RecordingFailed;
        public event EventHandler<RecordingStatusChangedEventArgs>? StatusChanged;
        public event EventHandler<AudioLevelEventArgs>? MicrophoneLevelChanged;

        public IReadOnlyList<DisplayInfo> GetDisplays() => _displays;
        public IReadOnlyList<WindowInfo> GetWindows() => _windows;
        public IReadOnlyList<CameraInfo> GetVideoCaptureDevices() => _cameras;
        public IReadOnlyList<AudioDeviceInfo> GetInputAudioDevices() => _inputDevices;
        public IReadOnlyList<AudioDeviceInfo> GetOutputAudioDevices() => Array.Empty<AudioDeviceInfo>();

        public void Start(RecordingRequest request)
        {
            if (ExceptionToThrowOnStart is not null)
            {
                throw ExceptionToThrowOnStart;
            }

            LastStartRequest = request;
        }

        public void Pause() => PauseCalls++;
        public void Resume() => ResumeCalls++;
        public void Stop() => StopCalls++;

        public void RaiseStatusChanged(RecordingState state)
        {
            CurrentState = state;
            StatusChanged?.Invoke(this, new RecordingStatusChangedEventArgs(state));
        }

        public void RaiseCompleted(string filePath)
        {
            CurrentState = RecordingState.Idle;
            RecordingCompleted?.Invoke(this, new RecordingCompletedEventArgs(filePath));
        }

        public void RaiseFailed(string error)
        {
            CurrentState = RecordingState.Idle;
            RecordingFailed?.Invoke(this, new RecordingFailedEventArgs(error));
        }

        public void RaiseMicrophoneLevel(double level)
        {
            MicrophoneLevelChanged?.Invoke(this, new AudioLevelEventArgs(level));
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        public AppSettings Current { get; private set; }
        public int SaveCount { get; private set; }

        public FakeSettingsService(AppSettings initial)
        {
            Current = initial;
        }

        public AppSettings Load() => Current;

        public void Save(AppSettings settings)
        {
            SaveCount++;
            Current = new AppSettings
            {
                OutputFolder = settings.OutputFolder,
                SourceType = settings.SourceType,
                SelectedDisplayDeviceName = settings.SelectedDisplayDeviceName,
                EnableWebcamOverlay = settings.EnableWebcamOverlay,
                SelectedCameraDeviceName = settings.SelectedCameraDeviceName,
                WebcamPosition = settings.WebcamPosition,
                WebcamWidthPx = settings.WebcamWidthPx,
                RecordSystemAudio = settings.RecordSystemAudio,
                RecordMicrophone = settings.RecordMicrophone,
                SelectedMicrophoneDeviceName = settings.SelectedMicrophoneDeviceName,
                Framerate = settings.Framerate,
                BitrateKbps = settings.BitrateKbps,
                Codec = settings.Codec,
                HardwareEncoding = settings.HardwareEncoding,
                ShowCursor = settings.ShowCursor,
                SystemAudioVolume = settings.SystemAudioVolume,
                MicrophoneVolume = settings.MicrophoneVolume,
                ForceMicrophoneMono = settings.ForceMicrophoneMono,
                AudioBitrateKbps = settings.AudioBitrateKbps,
                EnableCountdown = settings.EnableCountdown,
                MinimizeToTray = settings.MinimizeToTray,
                Theme = settings.Theme,
                Language = settings.Language,
                RecentRecordings = settings.RecentRecordings.ToList()
            };
        }
    }
}
