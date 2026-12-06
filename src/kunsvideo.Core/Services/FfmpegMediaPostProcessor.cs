using System.Diagnostics;
using System.Globalization;
using kunsvideo.Core.Abstractions;
using Serilog;

namespace kunsvideo.Core.Services;

/// <summary>
/// FFmpeg CLI implementation of <see cref="IMediaPostProcessor"/>.
/// </summary>
public sealed class FfmpegMediaPostProcessor : IMediaPostProcessor
{
    private readonly ILogger _logger = Log.ForContext<FfmpegMediaPostProcessor>();
    private readonly string? _ffmpegPath;

    public FfmpegMediaPostProcessor()
        : this(FindFfmpegOnPath())
    {
    }

    public FfmpegMediaPostProcessor(string? ffmpegExecutablePath)
    {
        _ffmpegPath = ffmpegExecutablePath;
    }

    public bool IsFfmpegAvailable =>
        !string.IsNullOrWhiteSpace(_ffmpegPath) && File.Exists(_ffmpegPath);

    public async Task<string> TrimAsync(
        string inputPath,
        string outputPath,
        TimeSpan start,
        TimeSpan end,
        CancellationToken cancellationToken = default)
    {
        EnsureValidInputs(inputPath, outputPath);
        if (start < TimeSpan.Zero || end <= start)
        {
            throw new ArgumentException("Bitiş süresi başlangıç süresinden büyük olmalıdır.");
        }

        var args = new List<string>
        {
            "-y",
            "-ss", FormatTimestamp(start),
            "-to", FormatTimestamp(end),
            "-i", inputPath,
            "-c", "copy",
            outputPath
        };

        await RunFfmpegAsync(args, cancellationToken).ConfigureAwait(false);
        return outputPath;
    }

    public async Task<string> ExportGifAsync(
        string inputPath,
        string outputPath,
        TimeSpan? start = null,
        TimeSpan? end = null,
        int fps = 12,
        int width = 720,
        CancellationToken cancellationToken = default)
    {
        EnsureValidInputs(inputPath, outputPath);
        if (start.HasValue && start.Value < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(start));
        }

        if (start.HasValue && end.HasValue && end.Value <= start.Value)
        {
            throw new ArgumentException("Bitiş süresi başlangıç süresinden büyük olmalıdır.");
        }

        var clampedFps = Math.Clamp(fps, 5, 30);
        var clampedWidth = Math.Clamp(width, 240, 1920) & ~1;

        var args = new List<string> { "-y" };
        if (start.HasValue)
        {
            args.Add("-ss");
            args.Add(FormatTimestamp(start.Value));
        }

        if (end.HasValue)
        {
            args.Add("-to");
            args.Add(FormatTimestamp(end.Value));
        }

        args.Add("-i");
        args.Add(inputPath);
        args.Add("-vf");
        args.Add($"fps={clampedFps},scale={clampedWidth}:-1:flags=lanczos,split[s0][s1];[s0]palettegen[p];[s1][p]paletteuse");
        args.Add(outputPath);

        await RunFfmpegAsync(args, cancellationToken).ConfigureAwait(false);
        return outputPath;
    }

    private void EnsureValidInputs(string inputPath, string outputPath)
    {
        if (!IsFfmpegAvailable)
        {
            throw new InvalidOperationException("FFmpeg bulunamadı. Yüklemek için: winget install Gyan.FFmpeg");
        }

        if (string.IsNullOrWhiteSpace(inputPath) || !File.Exists(inputPath))
        {
            throw new FileNotFoundException("Kaynak video dosyası bulunamadı.", inputPath);
        }

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new ArgumentException("Çıktı dosya yolu boş olamaz.", nameof(outputPath));
        }

        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    private async Task RunFfmpegAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _ffmpegPath!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };

        psi.ArgumentList.Add("-nostdin");
        foreach (var arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        _logger.Information("Running ffmpeg with args: {Args}", string.Join(" ", arguments));

        using var process = new Process { StartInfo = psi };
        process.Start();

        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        var stderr = await stderrTask.ConfigureAwait(false);
        _ = await stdoutTask.ConfigureAwait(false);

        if (process.ExitCode != 0)
        {
            var tail = string.Join(
                Environment.NewLine,
                stderr.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).TakeLast(5));
            _logger.Error("FFmpeg exited with code {ExitCode}: {Tail}", process.ExitCode, tail);
            throw new InvalidOperationException($"FFmpeg işlemi başarısız oldu (kod {process.ExitCode}): {tail}");
        }
    }

    private static string FormatTimestamp(TimeSpan ts) =>
        ts.ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture);

    private static string? FindFfmpegOnPath()
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathEnv))
        {
            return null;
        }

        foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(dir.Trim(), "ffmpeg.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            catch (ArgumentException)
            {
            }
        }

        return null;
    }
}
