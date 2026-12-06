using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using kunsvideo.App.Services;
using kunsvideo.Core.Abstractions;
using kunsvideo.Core.Models;
using kunsvideo.Core.Services;
using Serilog;

namespace kunsvideo.App.ViewModels;

/// <summary>
/// ViewModel driving the main recording window, webcam overlay, encoding, audio meters, and UX features.
/// </summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private const int MaxRecentRecordings = 10;

    private readonly IRecorderService _recorderService;
    private readonly ISettingsService _settingsService;
    private readonly Action<Action> _uiDispatcher;
    private readonly Func<Task<bool>>? _countdownRunner;
    private readonly Func<bool> _mediaFoundationCheck;
    private readonly Func<string, long?> _freeSpaceProvider;
    private readonly ILogger _logger = Log.ForContext<MainViewModel>();
    private readonly System.Timers.Timer _elapsedTimer;
    private readonly System.Timers.Timer _scheduleTimer;
    private readonly bool _isInitializing;
    private readonly AppSettings _settings;

    private TimeSpan _accumulatedElapsed;
    private DateTime? _segmentStartUtc;
    private long _lastDiskCheckTickMs;
    private DateTime? _scheduledStartUtc;

    [ObservableProperty]
    private string _outputFolder = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMonitorSource))]
    [NotifyPropertyChangedFor(nameof(IsWindowSource))]
    [NotifyPropertyChangedFor(nameof(IsRegionSource))]
    [NotifyPropertyChangedFor(nameof(ShowDisplaySelector))]
    [NotifyPropertyChangedFor(nameof(ShowWindowSelector))]
    [NotifyPropertyChangedFor(nameof(ShowRegionPicker))]
    private CaptureSourceType _sourceType = CaptureSourceType.Monitor;

    [ObservableProperty]
    private DisplayInfo? _selectedDisplay;

    [ObservableProperty]
    private WindowInfo? _selectedWindow;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RegionSummaryText))]
    private CaptureRegion? _selectedRegion;

    [ObservableProperty]
    private bool _enableWebcamOverlay;

    [ObservableProperty]
    private CameraInfo? _selectedCamera;

    [ObservableProperty]
    private WebcamPosition _webcamPosition = WebcamPosition.BottomRight;

    [ObservableProperty]
    private int _webcamWidthPx = 320;

    [ObservableProperty]
    private int _framerate = 30;

    [ObservableProperty]
    private int _bitrateKbps = 8000;

    [ObservableProperty]
    private VideoCodec _codec = VideoCodec.H264;

    [ObservableProperty]
    private bool _hardwareEncoding = true;

    [ObservableProperty]
    private bool _showCursor = true;

    [ObservableProperty]
    private bool _recordSystemAudio = true;

    [ObservableProperty]
    private bool _recordMicrophone;

    [ObservableProperty]
    private AudioDeviceInfo? _selectedMicrophone;

    [ObservableProperty]
    private int _systemAudioVolumePercent = 100;

    [ObservableProperty]
    private int _microphoneVolumePercent = 85;

    [ObservableProperty]
    private bool _forceMicrophoneMono = true;

    [ObservableProperty]
    private double _microphoneLevelPercent;

    [ObservableProperty]
    private bool _enableCountdown = true;

    [ObservableProperty]
    private bool _minimizeToTray = true;

    [ObservableProperty]
    private AppTheme _theme = AppTheme.Light;

    [ObservableProperty]
    private AppLanguage _language = AppLanguage.Tr;

    [ObservableProperty]
    private int _autoStopMinutes;

    [ObservableProperty]
    private string _scheduledStartTimeText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScheduleStatusText))]
    private bool _hasScheduledStart;

    [ObservableProperty]
    private string _elapsedTimeText = "00:00:00";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    private bool _isCountingDown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(CanPauseOrResume))]
    [NotifyPropertyChangedFor(nameof(CanStop))]
    [NotifyPropertyChangedFor(nameof(CanEditSettings))]
    [NotifyPropertyChangedFor(nameof(PauseResumeButtonText))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private RecordingState _state = RecordingState.Idle;

    [ObservableProperty]
    private string? _lastSavedFilePath;

    [ObservableProperty]
    private string? _errorMessage;

    public ObservableCollection<DisplayInfo> Displays { get; } = new();
    public ObservableCollection<WindowInfo> Windows { get; } = new();
    public ObservableCollection<CameraInfo> Cameras { get; } = new();
    public ObservableCollection<AudioDeviceInfo> Microphones { get; } = new();
    public ObservableCollection<string> RecentRecordings { get; } = new();

    public IReadOnlyList<int> AvailableFramerates { get; } = [24, 30, 60];
    public IReadOnlyList<int> AvailableBitratesKbps { get; } = [4000, 8000, 12000, 16000];
    public IReadOnlyList<VideoCodec> AvailableCodecs { get; } = [VideoCodec.H264, VideoCodec.Hevc];
    public IReadOnlyList<WebcamPosition> AvailableWebcamPositions { get; } =
        [WebcamPosition.BottomRight, WebcamPosition.BottomLeft, WebcamPosition.TopRight, WebcamPosition.TopLeft];
    public IReadOnlyList<int> AvailableWebcamWidths { get; } = [240, 320, 420];
    public IReadOnlyList<AppTheme> AvailableThemes { get; } = [AppTheme.Light, AppTheme.Dark];
    public IReadOnlyList<AppLanguage> AvailableLanguages { get; } = [AppLanguage.Tr, AppLanguage.En];

    public bool IsMonitorSource
    {
        get => SourceType == CaptureSourceType.Monitor;
        set
        {
            if (value) SourceType = CaptureSourceType.Monitor;
        }
    }

    public bool IsWindowSource
    {
        get => SourceType == CaptureSourceType.Window;
        set
        {
            if (value) SourceType = CaptureSourceType.Window;
        }
    }

    public bool IsRegionSource
    {
        get => SourceType == CaptureSourceType.Region;
        set
        {
            if (value) SourceType = CaptureSourceType.Region;
        }
    }

    public bool ShowDisplaySelector => SourceType is CaptureSourceType.Monitor or CaptureSourceType.Region;
    public bool ShowWindowSelector => SourceType == CaptureSourceType.Window;
    public bool ShowRegionPicker => SourceType == CaptureSourceType.Region;

    public string RegionSummaryText => SelectedRegion is { } r
        ? $"{r.Width}x{r.Height} px (X={r.Left}, Y={r.Top})"
        : ThemeAndLanguageService.GetNoRegionText(Language);

    public bool CanStart => State == RecordingState.Idle && !IsCountingDown;
    public bool CanPauseOrResume => State is RecordingState.Recording or RecordingState.Paused;
    public bool CanStop => State is RecordingState.Recording or RecordingState.Paused;
    public bool CanEditSettings => State == RecordingState.Idle && !IsCountingDown;
    public bool CanSelectMicrophone => RecordMicrophone && CanEditSettings;
    public bool CanEditSystemAudioVolume => RecordSystemAudio && CanEditSettings;
    public bool CanEditMicrophoneSettings => RecordMicrophone && CanEditSettings;
    public bool CanEditWebcamSettings => EnableWebcamOverlay && CanEditSettings;

    public string PauseResumeButtonText => ThemeAndLanguageService.GetPauseResumeText(Language, State);
    public string StatusText => ThemeAndLanguageService.GetStatusText(Language, State);

    public string ScheduleStatusText => HasScheduledStart && _scheduledStartUtc.HasValue
        ? (Language == AppLanguage.En
            ? $"Scheduled: {_scheduledStartUtc.Value.ToLocalTime():HH:mm}"
            : $"Zamanlandı: {_scheduledStartUtc.Value.ToLocalTime():HH:mm}")
        : string.Empty;

    public MainViewModel(
        IRecorderService recorderService,
        ISettingsService settingsService,
        Action<Action>? uiDispatcher = null,
        Func<Task<bool>>? countdownRunner = null,
        Func<bool>? mediaFoundationCheck = null,
        Func<string, long?>? freeSpaceProvider = null)
    {
        _recorderService = recorderService ?? throw new ArgumentNullException(nameof(recorderService));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _uiDispatcher = uiDispatcher ?? (action => action());
        _countdownRunner = countdownRunner;
        _mediaFoundationCheck = mediaFoundationCheck ?? (() => SystemHealthService.CheckMediaFoundation().IsMediaFoundationAvailable);
        _freeSpaceProvider = freeSpaceProvider ?? SystemHealthService.GetAvailableFreeSpaceBytes;

        _elapsedTimer = new System.Timers.Timer(250) { AutoReset = true };
        _elapsedTimer.Elapsed += OnElapsedTimerTick;
        _scheduleTimer = new System.Timers.Timer(1000) { AutoReset = true };
        _scheduleTimer.Elapsed += OnScheduleTimerTick;

        _isInitializing = true;
        _settings = _settingsService.Load();
        OutputFolder = _settings.OutputFolder;
        SourceType = _settings.SourceType;
        EnableWebcamOverlay = _settings.EnableWebcamOverlay;
        WebcamPosition = _settings.WebcamPosition;
        WebcamWidthPx = AvailableWebcamWidths.Contains(_settings.WebcamWidthPx) ? _settings.WebcamWidthPx : 320;
        Framerate = AvailableFramerates.Contains(_settings.Framerate) ? _settings.Framerate : 30;
        BitrateKbps = AvailableBitratesKbps.Contains(_settings.BitrateKbps) ? _settings.BitrateKbps : 8000;
        Codec = _settings.Codec;
        HardwareEncoding = _settings.HardwareEncoding;
        ShowCursor = _settings.ShowCursor;
        RecordSystemAudio = _settings.RecordSystemAudio;
        RecordMicrophone = _settings.RecordMicrophone;
        SystemAudioVolumePercent = Math.Clamp((int)Math.Round(_settings.SystemAudioVolume * 100f), 0, 100);
        MicrophoneVolumePercent = Math.Clamp((int)Math.Round(_settings.MicrophoneVolume * 100f), 0, 150);
        ForceMicrophoneMono = _settings.ForceMicrophoneMono;
        EnableCountdown = _settings.EnableCountdown;
        MinimizeToTray = _settings.MinimizeToTray;
        Theme = _settings.Theme;
        Language = _settings.Language;
        AutoStopMinutes = Math.Clamp(_settings.AutoStopMinutes, 0, 480);

        foreach (var path in (_settings.RecentRecordings ?? []).Take(MaxRecentRecordings))
        {
            if (!string.IsNullOrWhiteSpace(path))
            {
                RecentRecordings.Add(path);
            }
        }

        LastSavedFilePath = RecentRecordings.FirstOrDefault();

        RefreshSources();
        _isInitializing = false;

        if (!_mediaFoundationCheck())
        {
            ErrorMessage = ThemeAndLanguageService.GetValidationMessage(Language, "MediaFeaturePack");
        }

        _recorderService.StatusChanged += OnRecorderStatusChanged;
        _recorderService.RecordingCompleted += OnRecorderCompleted;
        _recorderService.RecordingFailed += OnRecorderFailed;
        _recorderService.MicrophoneLevelChanged += OnRecorderMicrophoneLevelChanged;
    }

    public void SetOutputFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        OutputFolder = folder.Trim();
    }

    public void SetRegion(CaptureRegion region)
    {
        SelectedRegion = region ?? throw new ArgumentNullException(nameof(region));
        ErrorMessage = null;
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartRecordingAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(OutputFolder))
        {
            ErrorMessage = ThemeAndLanguageService.GetValidationMessage(Language, "OutputFolder");
            return;
        }

        if (SourceType == CaptureSourceType.Window && (SelectedWindow is null || SelectedWindow.Handle == IntPtr.Zero))
        {
            ErrorMessage = ThemeAndLanguageService.GetValidationMessage(Language, "Window");
            return;
        }

        if (SourceType == CaptureSourceType.Region && SelectedRegion is null)
        {
            ErrorMessage = ThemeAndLanguageService.GetValidationMessage(Language, "Region");
            return;
        }

        if (EnableWebcamOverlay && SelectedCamera is null)
        {
            ErrorMessage = ThemeAndLanguageService.GetValidationMessage(Language, "Camera");
            return;
        }

        if (EnableCountdown && _countdownRunner is not null)
        {
            IsCountingDown = true;
            bool shouldProceed;
            try
            {
                shouldProceed = await _countdownRunner();
            }
            finally
            {
                IsCountingDown = false;
            }

            if (!shouldProceed)
            {
                return;
            }
        }

        try
        {
            SaveCurrentSettings();

            var fileName = $"kunsvideo_{DateTime.Now:yyyyMMdd_HHmmss}.mp4";
            var outputFilePath = Path.Combine(OutputFolder, fileName);

            var request = new RecordingRequest
            {
                OutputFilePath = outputFilePath,
                SourceType = SourceType,
                DisplayDeviceName = SelectedDisplay?.DeviceName,
                WindowHandle = SourceType == CaptureSourceType.Window ? SelectedWindow?.Handle : null,
                Region = SourceType == CaptureSourceType.Region ? SelectedRegion : null,
                RecordSystemAudio = RecordSystemAudio,
                RecordMicrophone = RecordMicrophone,
                MicrophoneDeviceName = RecordMicrophone ? SelectedMicrophone?.DeviceName : null,
                Framerate = Framerate,
                BitrateKbps = BitrateKbps,
                Codec = Codec,
                HardwareEncoding = HardwareEncoding,
                ShowCursor = ShowCursor,
                SystemAudioVolume = SystemAudioVolumePercent / 100f,
                MicrophoneVolume = MicrophoneVolumePercent / 100f,
                ForceMicrophoneMono = ForceMicrophoneMono,
                AudioBitrateKbps = _settings.AudioBitrateKbps > 0 ? _settings.AudioBitrateKbps : 192,
                EnableWebcamOverlay = EnableWebcamOverlay,
                CameraDeviceName = EnableWebcamOverlay ? SelectedCamera?.DeviceName : null,
                WebcamPosition = WebcamPosition,
                WebcamWidthPx = WebcamWidthPx
            };

            _recorderService.Start(request);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to start recording.");
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task ToggleStartStopAsync()
    {
        if (CanStart)
        {
            await StartRecordingAsync();
        }
        else if (CanStop)
        {
            StopRecording();
        }
    }

    [RelayCommand(CanExecute = nameof(CanPauseOrResume))]
    private void PauseResumeRecording()
    {
        try
        {
            if (State == RecordingState.Recording)
            {
                _recorderService.Pause();
            }
            else if (State == RecordingState.Paused)
            {
                _recorderService.Resume();
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to pause/resume recording.");
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void StopRecording()
    {
        try
        {
            _recorderService.Stop();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to stop recording.");
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(CanEditSettings))]
    private void SetSchedule()
    {
        ErrorMessage = null;
        if (!TimeSpan.TryParseExact(
                ScheduledStartTimeText.Trim(),
                [@"hh\:mm", @"h\:mm"],
                CultureInfo.InvariantCulture,
                out var timeOfDay) ||
            timeOfDay < TimeSpan.Zero ||
            timeOfDay >= TimeSpan.FromDays(1))
        {
            ErrorMessage = ThemeAndLanguageService.GetValidationMessage(Language, "ScheduleFormat");
            return;
        }

        var nowLocal = DateTime.Now;
        var targetLocal = nowLocal.Date.Add(timeOfDay);
        if (targetLocal <= nowLocal)
        {
            targetLocal = targetLocal.AddDays(1);
        }

        _scheduledStartUtc = targetLocal.ToUniversalTime();
        HasScheduledStart = true;
        OnPropertyChanged(nameof(ScheduleStatusText));
        _scheduleTimer.Start();
    }

    [RelayCommand]
    private void CancelSchedule()
    {
        _scheduleTimer.Stop();
        _scheduledStartUtc = null;
        HasScheduledStart = false;
        OnPropertyChanged(nameof(ScheduleStatusText));
    }

    [RelayCommand(CanExecute = nameof(CanEditSettings))]
    private void RefreshSources()
    {
        RefreshDisplays();
        RefreshWindows();
        RefreshCameras();
        RefreshAudioDevices();
    }

    [RelayCommand(CanExecute = nameof(CanEditSettings))]
    private void RefreshAudioDevices()
    {
        var previousDeviceName = SelectedMicrophone?.DeviceName ?? _settings.SelectedMicrophoneDeviceName;
        var devices = _recorderService.GetInputAudioDevices();

        Microphones.Clear();
        foreach (var device in devices)
        {
            Microphones.Add(device);
        }

        SelectedMicrophone = Microphones.FirstOrDefault(d => d.DeviceName == previousDeviceName)
            ?? Microphones.FirstOrDefault(d => d.IsDefault)
            ?? Microphones.FirstOrDefault();
    }

    private void RefreshDisplays()
    {
        var previousDisplayName = SelectedDisplay?.DeviceName ?? _settings.SelectedDisplayDeviceName;
        var displays = _recorderService.GetDisplays();

        Displays.Clear();
        foreach (var display in displays)
        {
            Displays.Add(display);
        }

        SelectedDisplay = Displays.FirstOrDefault(d => d.DeviceName == previousDisplayName)
            ?? Displays.FirstOrDefault(d => d.IsPrimary)
            ?? Displays.FirstOrDefault();
    }

    private void RefreshWindows()
    {
        var previousHandle = SelectedWindow?.Handle;
        var windows = _recorderService.GetWindows();

        Windows.Clear();
        foreach (var window in windows)
        {
            Windows.Add(window);
        }

        SelectedWindow = previousHandle.HasValue
            ? Windows.FirstOrDefault(w => w.Handle == previousHandle.Value) ?? Windows.FirstOrDefault()
            : Windows.FirstOrDefault();
    }

    private void RefreshCameras()
    {
        var previousCameraName = SelectedCamera?.DeviceName ?? _settings.SelectedCameraDeviceName;
        var cameras = _recorderService.GetVideoCaptureDevices();

        Cameras.Clear();
        foreach (var camera in cameras)
        {
            Cameras.Add(camera);
        }

        SelectedCamera = Cameras.FirstOrDefault(c => c.DeviceName == previousCameraName)
            ?? Cameras.FirstOrDefault();
    }

    partial void OnOutputFolderChanged(string value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnSourceTypeChanged(CaptureSourceType value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnSelectedDisplayChanged(DisplayInfo? value)
    {
        if (!_isInitializing)
        {
            SelectedRegion = null;
            SaveCurrentSettings();
        }
    }

    partial void OnEnableWebcamOverlayChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEditWebcamSettings));
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnSelectedCameraChanged(CameraInfo? value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnWebcamPositionChanged(WebcamPosition value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnWebcamWidthPxChanged(int value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnFramerateChanged(int value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnBitrateKbpsChanged(int value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnCodecChanged(VideoCodec value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnHardwareEncodingChanged(bool value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnShowCursorChanged(bool value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnRecordSystemAudioChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEditSystemAudioVolume));
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnRecordMicrophoneChanged(bool value)
    {
        OnPropertyChanged(nameof(CanSelectMicrophone));
        OnPropertyChanged(nameof(CanEditMicrophoneSettings));
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnSelectedMicrophoneChanged(AudioDeviceInfo? value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnSystemAudioVolumePercentChanged(int value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnMicrophoneVolumePercentChanged(int value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnForceMicrophoneMonoChanged(bool value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnEnableCountdownChanged(bool value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnMinimizeToTrayChanged(bool value)
    {
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnThemeChanged(AppTheme value)
    {
        ThemeAndLanguageService.ApplyTheme(value);
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnLanguageChanged(AppLanguage value)
    {
        ThemeAndLanguageService.ApplyLanguage(value);
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(PauseResumeButtonText));
        OnPropertyChanged(nameof(RegionSummaryText));
        OnPropertyChanged(nameof(ScheduleStatusText));
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnAutoStopMinutesChanged(int value)
    {
        if (value < 0) AutoStopMinutes = 0;
        else if (value > 480) AutoStopMinutes = 480;
        if (!_isInitializing) SaveCurrentSettings();
    }

    partial void OnIsCountingDownChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEditSettings));
        OnPropertyChanged(nameof(CanSelectMicrophone));
        OnPropertyChanged(nameof(CanEditSystemAudioVolume));
        OnPropertyChanged(nameof(CanEditMicrophoneSettings));
        OnPropertyChanged(nameof(CanEditWebcamSettings));
        StartRecordingCommand.NotifyCanExecuteChanged();
        RefreshSourcesCommand.NotifyCanExecuteChanged();
        RefreshAudioDevicesCommand.NotifyCanExecuteChanged();
    }

    partial void OnStateChanged(RecordingState value)
    {
        UpdateElapsedTimerForState(value);
        OnPropertyChanged(nameof(CanSelectMicrophone));
        OnPropertyChanged(nameof(CanEditSystemAudioVolume));
        OnPropertyChanged(nameof(CanEditMicrophoneSettings));
        OnPropertyChanged(nameof(CanEditWebcamSettings));
        StartRecordingCommand.NotifyCanExecuteChanged();
        PauseResumeRecordingCommand.NotifyCanExecuteChanged();
        StopRecordingCommand.NotifyCanExecuteChanged();
        RefreshSourcesCommand.NotifyCanExecuteChanged();
        RefreshAudioDevicesCommand.NotifyCanExecuteChanged();
    }

    private void UpdateElapsedTimerForState(RecordingState state)
    {
        switch (state)
        {
            case RecordingState.Recording:
                _segmentStartUtc = DateTime.UtcNow;
                _elapsedTimer.Start();
                break;
            case RecordingState.Paused:
                if (_segmentStartUtc.HasValue)
                {
                    _accumulatedElapsed += DateTime.UtcNow - _segmentStartUtc.Value;
                    _segmentStartUtc = null;
                }
                _elapsedTimer.Stop();
                UpdateElapsedTimeText();
                break;
            case RecordingState.Idle:
                _elapsedTimer.Stop();
                _accumulatedElapsed = TimeSpan.Zero;
                _segmentStartUtc = null;
                ElapsedTimeText = "00:00:00";
                MicrophoneLevelPercent = 0;
                break;
        }
    }

    private void OnElapsedTimerTick(object? sender, ElapsedEventArgs e)
    {
        _uiDispatcher(() =>
        {
            var total = UpdateElapsedTimeText();
            CheckAutoStop(total);

            var now = Environment.TickCount64;
            if (now - _lastDiskCheckTickMs >= 5000)
            {
                _lastDiskCheckTickMs = now;
                CheckRecordingDiskSpace();
            }
        });
    }

    private void OnScheduleTimerTick(object? sender, ElapsedEventArgs e)
    {
        if (!HasScheduledStart || !_scheduledStartUtc.HasValue || DateTime.UtcNow < _scheduledStartUtc.Value)
        {
            return;
        }

        _uiDispatcher(async () =>
        {
            if (!HasScheduledStart || !_scheduledStartUtc.HasValue || DateTime.UtcNow < _scheduledStartUtc.Value)
            {
                return;
            }

            CancelSchedule();
            if (CanStart)
            {
                await StartRecordingAsync();
            }
        });
    }

    internal void CheckAutoStop(TimeSpan elapsed)
    {
        if (State == RecordingState.Recording &&
            AutoStopMinutes > 0 &&
            elapsed >= TimeSpan.FromMinutes(AutoStopMinutes))
        {
            _logger.Information("Auto-stop duration ({Minutes} min) reached; stopping recording.", AutoStopMinutes);
            StopRecording();
        }
    }

    internal void CheckRecordingDiskSpace()
    {
        if (State != RecordingState.Recording || string.IsNullOrWhiteSpace(OutputFolder))
        {
            return;
        }

        var freeBytes = _freeSpaceProvider(OutputFolder);
        if (freeBytes.HasValue && freeBytes.Value < SystemHealthService.MinimumFreeSpaceBytes)
        {
            _logger.Warning("Low disk space detected ({FreeBytes} bytes). Stopping recording.", freeBytes.Value);
            StopRecording();
            ErrorMessage = ThemeAndLanguageService.GetValidationMessage(Language, "LowDiskSpace");
        }
    }

    private TimeSpan UpdateElapsedTimeText()
    {
        var total = _accumulatedElapsed;
        if (_segmentStartUtc.HasValue)
        {
            total += DateTime.UtcNow - _segmentStartUtc.Value;
        }

        ElapsedTimeText = total.ToString(@"hh\:mm\:ss");
        return total;
    }

    private void OnRecorderStatusChanged(object? sender, RecordingStatusChangedEventArgs e)
    {
        _uiDispatcher(() => State = e.State);
    }

    private void OnRecorderCompleted(object? sender, RecordingCompletedEventArgs e)
    {
        _uiDispatcher(() =>
        {
            LastSavedFilePath = e.FilePath;
            ErrorMessage = null;
            AddRecentRecording(e.FilePath);
        });
    }

    private void OnRecorderFailed(object? sender, RecordingFailedEventArgs e)
    {
        _uiDispatcher(() =>
        {
            ErrorMessage = string.IsNullOrWhiteSpace(e.ErrorMessage)
                ? ThemeAndLanguageService.GetValidationMessage(Language, "UnexpectedError")
                : e.ErrorMessage;
            State = _recorderService.CurrentState;
        });
    }

    private void OnRecorderMicrophoneLevelChanged(object? sender, AudioLevelEventArgs e)
    {
        _uiDispatcher(() => MicrophoneLevelPercent = Math.Round(e.Level * 100.0, 1));
    }

    private void AddRecentRecording(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        for (var i = RecentRecordings.Count - 1; i >= 0; i--)
        {
            if (string.Equals(RecentRecordings[i], filePath, StringComparison.OrdinalIgnoreCase))
            {
                RecentRecordings.RemoveAt(i);
            }
        }

        RecentRecordings.Insert(0, filePath);
        while (RecentRecordings.Count > MaxRecentRecordings)
        {
            RecentRecordings.RemoveAt(RecentRecordings.Count - 1);
        }

        SaveCurrentSettings();
    }

    private void SaveCurrentSettings()
    {
        _settings.OutputFolder = OutputFolder;
        _settings.SourceType = SourceType;
        _settings.SelectedDisplayDeviceName = SelectedDisplay?.DeviceName;
        _settings.EnableWebcamOverlay = EnableWebcamOverlay;
        _settings.SelectedCameraDeviceName = SelectedCamera?.DeviceName;
        _settings.WebcamPosition = WebcamPosition;
        _settings.WebcamWidthPx = WebcamWidthPx;
        _settings.Framerate = Framerate;
        _settings.BitrateKbps = BitrateKbps;
        _settings.Codec = Codec;
        _settings.HardwareEncoding = HardwareEncoding;
        _settings.ShowCursor = ShowCursor;
        _settings.RecordSystemAudio = RecordSystemAudio;
        _settings.RecordMicrophone = RecordMicrophone;
        _settings.SelectedMicrophoneDeviceName = SelectedMicrophone?.DeviceName;
        _settings.SystemAudioVolume = SystemAudioVolumePercent / 100f;
        _settings.MicrophoneVolume = MicrophoneVolumePercent / 100f;
        _settings.ForceMicrophoneMono = ForceMicrophoneMono;
        _settings.EnableCountdown = EnableCountdown;
        _settings.MinimizeToTray = MinimizeToTray;
        _settings.Theme = Theme;
        _settings.Language = Language;
        _settings.AutoStopMinutes = AutoStopMinutes;
        _settings.RecentRecordings = RecentRecordings.ToList();

        try
        {
            _settingsService.Save(_settings);
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Failed to persist settings.");
        }
    }

    public void Dispose()
    {
        _elapsedTimer.Elapsed -= OnElapsedTimerTick;
        _elapsedTimer.Dispose();
        _scheduleTimer.Elapsed -= OnScheduleTimerTick;
        _scheduleTimer.Dispose();
        _recorderService.StatusChanged -= OnRecorderStatusChanged;
        _recorderService.RecordingCompleted -= OnRecorderCompleted;
        _recorderService.RecordingFailed -= OnRecorderFailed;
        _recorderService.MicrophoneLevelChanged -= OnRecorderMicrophoneLevelChanged;
    }
}
