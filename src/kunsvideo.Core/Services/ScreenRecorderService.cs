using kunsvideo.Core.Abstractions;
using kunsvideo.Core.Models;
using ScreenRecorderLib;
using Serilog;

namespace kunsvideo.Core.Services;

/// <summary>
/// ScreenRecorderLib 7.x implementation of <see cref="IRecorderService"/>.
/// </summary>
public sealed class ScreenRecorderService : IRecorderService
{
    private readonly ILogger _logger = Log.ForContext<ScreenRecorderService>();
    private readonly object _syncLock = new();
    private Recorder? _recorder;
    private RecordingState _currentState = RecordingState.Idle;
    private string? _microphoneSourceId;
    private long _lastAudioLevelTickMs;
    private bool _disposed;

    public RecordingState CurrentState
    {
        get
        {
            lock (_syncLock)
            {
                return _currentState;
            }
        }
    }

    public event EventHandler<RecordingCompletedEventArgs>? RecordingCompleted;
    public event EventHandler<Models.RecordingFailedEventArgs>? RecordingFailed;
    public event EventHandler<RecordingStatusChangedEventArgs>? StatusChanged;
    public event EventHandler<AudioLevelEventArgs>? MicrophoneLevelChanged;

    public IReadOnlyList<DisplayInfo> GetDisplays()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        try
        {
            var win32Monitors = Win32MonitorHelper.GetMonitors();
            return Recorder.GetDisplays()
                .Select(d =>
                {
                    var hasBounds = win32Monitors.TryGetValue(d.DeviceName, out var bounds);
                    var friendly = string.IsNullOrWhiteSpace(d.FriendlyName) ? d.DeviceName : d.FriendlyName;
                    return new DisplayInfo(
                        d.DeviceName,
                        friendly,
                        hasBounds && bounds!.IsPrimary,
                        hasBounds ? bounds!.Left : 0,
                        hasBounds ? bounds!.Top : 0,
                        hasBounds ? bounds!.Width : 0,
                        hasBounds ? bounds!.Height : 0);
                })
                .OrderByDescending(d => d.IsPrimary)
                .ThenBy(d => d.DeviceName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Failed to enumerate displays.");
            return Array.Empty<DisplayInfo>();
        }
    }

    public IReadOnlyList<WindowInfo> GetWindows()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        try
        {
            return Recorder.GetWindows()
                .Where(w => w.Handle != IntPtr.Zero && !string.IsNullOrWhiteSpace(w.Title))
                .Select(w => new WindowInfo(w.Handle, w.Title))
                .OrderBy(w => w.Title, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Failed to enumerate windows.");
            return Array.Empty<WindowInfo>();
        }
    }

    public IReadOnlyList<CameraInfo> GetVideoCaptureDevices()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        try
        {
            return Recorder.GetSystemVideoCaptureDevices()
                .Where(c => !string.IsNullOrWhiteSpace(c.DeviceName))
                .Select(c => new CameraInfo(
                    c.DeviceName,
                    string.IsNullOrWhiteSpace(c.FriendlyName) ? c.DeviceName : c.FriendlyName))
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Failed to enumerate video capture devices.");
            return Array.Empty<CameraInfo>();
        }
    }

    public IReadOnlyList<AudioDeviceInfo> GetInputAudioDevices()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        try
        {
            return Recorder.GetSystemAudioCaptureDevices()
                .Select(d => new AudioDeviceInfo(
                    d.DeviceName,
                    string.IsNullOrWhiteSpace(d.FriendlyName) ? d.DeviceName : d.FriendlyName,
                    IsInput: true,
                    IsDefault: d.IsDefaultDevice))
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Failed to enumerate input audio devices.");
            return Array.Empty<AudioDeviceInfo>();
        }
    }

    public IReadOnlyList<AudioDeviceInfo> GetOutputAudioDevices()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        try
        {
            return Recorder.GetSystemAudioLoopbackDevices()
                .Select(d => new AudioDeviceInfo(
                    d.DeviceName,
                    string.IsNullOrWhiteSpace(d.FriendlyName) ? d.DeviceName : d.FriendlyName,
                    IsInput: false,
                    IsDefault: d.IsDefaultDevice))
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Failed to enumerate output audio devices.");
            return Array.Empty<AudioDeviceInfo>();
        }
    }

    public void Start(RecordingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(request.OutputFilePath))
        {
            throw new ArgumentException("Output file path cannot be empty.", nameof(request));
        }

        var outputDir = Path.GetDirectoryName(request.OutputFilePath);
        if (!string.IsNullOrWhiteSpace(outputDir))
        {
            EnsureOutputDirectoryWritable(outputDir);
        }

        Recorder recorder;
        lock (_syncLock)
        {
            if (_currentState != RecordingState.Idle)
            {
                throw new InvalidOperationException($"Cannot start recording while state is {_currentState}.");
            }

            CleanupRecorderLocked();

            var options = BuildRecorderOptions(request);
            recorder = Recorder.CreateRecorder(options);
            recorder.OnRecordingComplete += OnRecorderComplete;
            recorder.OnRecordingFailed += OnRecorderFailed;
            recorder.OnStatusChanged += OnRecorderStatusChanged;
            recorder.OnAudioPacketRecorded += OnRecorderAudioPacketRecorded;
            _recorder = recorder;
        }

        _logger.Information(
            "Starting recording to {OutputFilePath} (SystemAudio={SystemAudio}, Microphone={Microphone})",
            request.OutputFilePath,
            request.RecordSystemAudio,
            request.RecordMicrophone);

        recorder.Record(request.OutputFilePath);
    }

    public void Pause()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        Recorder? recorder;
        lock (_syncLock)
        {
            if (_currentState != RecordingState.Recording || _recorder is null)
            {
                return;
            }

            recorder = _recorder;
        }

        _logger.Information("Pausing recording.");
        recorder.Pause();
    }

    public void Resume()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        Recorder? recorder;
        lock (_syncLock)
        {
            if (_currentState != RecordingState.Paused || _recorder is null)
            {
                return;
            }

            recorder = _recorder;
        }

        _logger.Information("Resuming recording.");
        recorder.Resume();
    }

    public void Stop()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        Recorder? recorder;
        lock (_syncLock)
        {
            if (_currentState is not (RecordingState.Recording or RecordingState.Paused) || _recorder is null)
            {
                return;
            }

            recorder = _recorder;
        }

        _logger.Information("Stopping recording.");
        recorder.Stop();
    }

    public void Dispose()
    {
        lock (_syncLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CleanupRecorderLocked();
            _currentState = RecordingState.Idle;
        }
    }

    private RecorderOptions BuildRecorderOptions(RecordingRequest request)
    {
        var audioSources = new List<AudioSourceBase>();

        if (request.RecordSystemAudio)
        {
            var loopback = !string.IsNullOrWhiteSpace(request.OutputDeviceName)
                ? new LoopbackAudioSource(request.OutputDeviceName)
                : LoopbackAudioSource.Default;

            if (loopback is not null)
            {
                loopback.IsAudioCaptureEnabled = true;
                loopback.Volume = Math.Clamp(request.SystemAudioVolume, 0f, 1.5f);
                audioSources.Add(loopback);
            }
            else
            {
                _logger.Warning("System audio recording requested, but no loopback output device is available.");
            }
        }

        if (request.RecordMicrophone)
        {
            var capture = !string.IsNullOrWhiteSpace(request.MicrophoneDeviceName)
                ? new CaptureAudioSource(request.MicrophoneDeviceName)
                : CaptureAudioSource.Default;

            if (capture is not null)
            {
                capture.IsAudioCaptureEnabled = true;
                capture.Volume = Math.Clamp(request.MicrophoneVolume, 0f, 1.5f);
                // Do not set capture.ForceMono = true; ScreenRecorderLib 7.0.1 hits native heap corruption (0xC0000374).
                // Instead, downmix cleanly via AudioOptions.Channels = AudioChannels.Mono below.
                _microphoneSourceId = capture.ID;
                audioSources.Add(capture);
            }
            else
            {
                _microphoneSourceId = null;
                _logger.Warning("Microphone recording requested, but no capture input device is available.");
            }
        }
        else
        {
            _microphoneSourceId = null;
        }

        var framerate = request.Framerate > 0 ? request.Framerate : 30;
        var bitrateKbps = request.BitrateKbps > 0 ? request.BitrateKbps : 8000;
        var recorderLogPath = GetRecorderLogPath();
        var videoSource = BuildVideoSource(request);
        var overlayOptions = BuildOverlayOptions(request);
        IVideoEncoder videoEncoder = request.Codec == VideoCodec.Hevc
            ? new H265VideoEncoder
            {
                BitrateMode = H265BitrateControlMode.CBR,
                EncoderProfile = H265Profile.Main
            }
            : new H264VideoEncoder
            {
                BitrateMode = H264BitrateControlMode.CBR,
                EncoderProfile = H264Profile.Main
            };

        return new RecorderOptions
        {
            LogOptions = new LogOptions
            {
                IsLogEnabled = true,
                LogSeverityLevel = ScreenRecorderLib.LogLevel.Warn,
                LogFilePath = recorderLogPath
            },
            SourceOptions = new SourceOptions
            {
                RecordingSources = new List<RecordingSourceBase> { videoSource }
            },
            OverlayOptions = overlayOptions,
            MouseOptions = new MouseOptions
            {
                IsMousePointerEnabled = request.ShowCursor
            },
            AudioOptions = new AudioOptions
            {
                IsAudioEnabled = audioSources.Count > 0,
                IsAudioPacketPreviewEnabled = request.RecordMicrophone && _microphoneSourceId is not null,
                Bitrate = MapAudioBitrate(request.AudioBitrateKbps),
                Channels = (request.RecordMicrophone && request.ForceMicrophoneMono)
                    ? AudioChannels.Mono
                    : AudioChannels.Stereo,
                AudioSources = audioSources
            },
            VideoEncoderOptions = new VideoEncoderOptions
            {
                Framerate = framerate,
                Bitrate = bitrateKbps * 1000,
                IsFixedFramerate = false,
                IsHardwareEncodingEnabled = request.HardwareEncoding,
                // Windows Media Foundation fragmented MP4 sink writer rejects HEVC; enable fMP4 for H.264 only.
                IsFragmentedMp4Enabled = request.Codec == VideoCodec.H264,
                Encoder = videoEncoder
            }
        };
    }

    private static RecordingSourceBase BuildVideoSource(RecordingRequest request)
    {
        switch (request.SourceType)
        {
            case CaptureSourceType.Window:
                if (request.WindowHandle is not { } windowHandle || windowHandle == IntPtr.Zero)
                {
                    throw new InvalidOperationException("Pencere kaydı için geçerli bir pencere seçilmelidir.");
                }

                return new WindowRecordingSource(windowHandle)
                {
                    IsCursorCaptureEnabled = request.ShowCursor
                };

            case CaptureSourceType.Region:
                if (request.Region is not { } region)
                {
                    throw new InvalidOperationException("Bölge kaydı için geçerli bir ekran alanı seçilmelidir.");
                }

                var regionDisplay = CreateDisplaySource(request.DisplayDeviceName, request.ShowCursor);
                var evenWidth = Math.Max(64, region.Width & ~1);
                var evenHeight = Math.Max(64, region.Height & ~1);
                regionDisplay.SourceRect = new ScreenRect(
                    Math.Max(0, region.Left),
                    Math.Max(0, region.Top),
                    evenWidth,
                    evenHeight);
                return regionDisplay;

            case CaptureSourceType.Monitor:
            default:
                return CreateDisplaySource(request.DisplayDeviceName, request.ShowCursor);
        }
    }

    private static DisplayRecordingSource CreateDisplaySource(string? displayDeviceName, bool showCursor)
    {
        var source = !string.IsNullOrWhiteSpace(displayDeviceName)
            ? new DisplayRecordingSource(displayDeviceName)
            : DisplayRecordingSource.MainMonitor;

        source.IsCursorCaptureEnabled = showCursor;
        return source;
    }

    private OverLayOptions BuildOverlayOptions(RecordingRequest request)
    {
        if (!request.EnableWebcamOverlay)
        {
            return new OverLayOptions();
        }

        var cameraDevice = !string.IsNullOrWhiteSpace(request.CameraDeviceName)
            ? request.CameraDeviceName
            : Recorder.GetSystemVideoCaptureDevices().FirstOrDefault()?.DeviceName;

        if (string.IsNullOrWhiteSpace(cameraDevice))
        {
            _logger.Warning("Webcam overlay requested, but no camera device is available.");
            return new OverLayOptions();
        }

        var width = Math.Clamp(request.WebcamWidthPx, 160, 640) & ~1;
        var height = ((int)Math.Round(width * 9.0 / 16.0)) & ~1;

        var overlay = new VideoCaptureOverlay(cameraDevice)
        {
            AnchorPoint = MapAnchor(request.WebcamPosition),
            Offset = new ScreenSize(24, 24),
            Size = new ScreenSize(width, height),
            Stretch = StretchMode.Uniform
        };

        return new OverLayOptions
        {
            Overlays = new List<RecordingOverlayBase> { overlay }
        };
    }

    private static Anchor MapAnchor(WebcamPosition position) => position switch
    {
        WebcamPosition.TopLeft => Anchor.TopLeft,
        WebcamPosition.TopRight => Anchor.TopRight,
        WebcamPosition.BottomLeft => Anchor.BottomLeft,
        _ => Anchor.BottomRight
    };

    private static AudioBitrate MapAudioBitrate(int kbps) => kbps switch
    {
        <= 96 => AudioBitrate.bitrate_96kbps,
        <= 128 => AudioBitrate.bitrate_128kbps,
        <= 160 => AudioBitrate.bitrate_160kbps,
        _ => AudioBitrate.bitrate_192kbps
    };

    private void OnRecorderStatusChanged(object? sender, RecordingStatusEventArgs e)
    {
        var mapped = e.Status switch
        {
            RecorderStatus.Idle => RecordingState.Idle,
            RecorderStatus.Recording => RecordingState.Recording,
            RecorderStatus.Paused => RecordingState.Paused,
            RecorderStatus.Finishing => RecordingState.Finishing,
            _ => RecordingState.Idle
        };

        lock (_syncLock)
        {
            _currentState = mapped;
        }

        _logger.Information("Recorder status changed to {State}.", mapped);
        StatusChanged?.Invoke(this, new RecordingStatusChangedEventArgs(mapped));
        if (mapped is RecordingState.Idle or RecordingState.Paused)
        {
            MicrophoneLevelChanged?.Invoke(this, new AudioLevelEventArgs(0.0));
        }
    }

    private void OnRecorderAudioPacketRecorded(object? sender, AudioDataRecordedEventArgs e)
    {
        var now = Environment.TickCount64;
        var prev = Interlocked.Read(ref _lastAudioLevelTickMs);
        if (now - prev < 60 || Interlocked.CompareExchange(ref _lastAudioLevelTickMs, now, prev) != prev)
        {
            return;
        }

        var micSourceId = _microphoneSourceId;
        double level = 0.0;
        if (e.AudioData?.Sources is { Count: > 0 } sources && !string.IsNullOrEmpty(micSourceId))
        {
            var micPacket = sources.FirstOrDefault(s => string.Equals(s.Id, micSourceId, StringComparison.Ordinal));
            level = micPacket?.Gain ?? e.AudioData.Gain;
        }
        else if (e.AudioData is not null)
        {
            level = e.AudioData.Gain;
        }

        MicrophoneLevelChanged?.Invoke(this, new AudioLevelEventArgs(level));
    }

    private void OnRecorderComplete(object? sender, RecordingCompleteEventArgs e)
    {
        _logger.Information("Recording completed: {FilePath}", e.FilePath);
        RecordingCompleted?.Invoke(this, new RecordingCompletedEventArgs(e.FilePath));
    }

    private void OnRecorderFailed(object? sender, ScreenRecorderLib.RecordingFailedEventArgs e)
    {
        _logger.Error("Recording failed: {Error}", e.Error);
        lock (_syncLock)
        {
            _currentState = RecordingState.Idle;
        }

        RecordingFailed?.Invoke(this, new Models.RecordingFailedEventArgs(e.Error));
    }

    private void CleanupRecorderLocked()
    {
        if (_recorder is null)
        {
            return;
        }

        _recorder.OnRecordingComplete -= OnRecorderComplete;
        _recorder.OnRecordingFailed -= OnRecorderFailed;
        _recorder.OnStatusChanged -= OnRecorderStatusChanged;
        _recorder.OnAudioPacketRecorded -= OnRecorderAudioPacketRecorded;
        _recorder.Dispose();
        _recorder = null;
        _microphoneSourceId = null;
    }

    private static string GetRecorderLogPath()
    {
        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "kunsvideo",
            "logs");
        Directory.CreateDirectory(logDir);
        return Path.Combine(logDir, "screenrecorder.log");
    }

    private void EnsureOutputDirectoryWritable(string outputDir)
    {
        try
        {
            Directory.CreateDirectory(outputDir);
            var probeFile = Path.Combine(outputDir, $".kunsvideo_write_test_{Guid.NewGuid():N}.tmp");
            using (File.Create(probeFile))
            {
            }

            File.Delete(probeFile);
        }
        catch (Exception ex) when (ex is FileNotFoundException or UnauthorizedAccessException)
        {
            _logger.Warning(ex, "Write access denied to output directory {OutputDir}.", outputDir);
            throw new UnauthorizedAccessException(
                $"Çıktı klasörüne yazma izni engellendi ({outputDir}). Windows Güvenliği 'Denetimli Klasör Erişimi' bu uygulamayı engelliyor olabilir. Uygulamaya izin verin veya farklı bir klasör (ör. {AppSettings.GetFallbackOutputFolder()}) seçin.",
                ex);
        }

        var freeSpace = SystemHealthService.GetAvailableFreeSpaceBytes(outputDir);
        if (freeSpace.HasValue && freeSpace.Value < SystemHealthService.MinimumFreeSpaceBytes)
        {
            var freeMb = freeSpace.Value / (1024 * 1024);
            throw new IOException(
                $"Yetersiz disk alanı ({freeMb} MB boş). Kayda başlamak için en az 100 MB boş alan gereklidir.");
        }
    }
}
