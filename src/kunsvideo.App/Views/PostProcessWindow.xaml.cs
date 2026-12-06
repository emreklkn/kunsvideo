using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using kunsvideo.Core.Abstractions;
using kunsvideo.Core.Models;

namespace kunsvideo.App.Views;

/// <summary>
/// Modal dialog for trimming MP4 files and exporting optimized GIFs via FFmpeg.
/// </summary>
public partial class PostProcessWindow : Window
{
    private readonly string _inputFilePath;
    private readonly IMediaPostProcessor _postProcessor;
    private readonly AppLanguage _language;
    private string? _lastOutputPath;

    public PostProcessWindow(string inputFilePath, IMediaPostProcessor postProcessor, AppLanguage language)
    {
        _inputFilePath = inputFilePath;
        _postProcessor = postProcessor;
        _language = language;

        InitializeComponent();

        FileNameText.Text = Path.GetFileName(inputFilePath);
        GifFpsBox.ItemsSource = new[] { 10, 12, 15 };
        GifFpsBox.SelectedItem = 12;
        GifWidthBox.ItemsSource = new[] { 480, 720, 960 };
        GifWidthBox.SelectedItem = 720;

        if (_language == AppLanguage.En)
        {
            Title = "Trim Video & Export GIF";
            TrimButton.Content = "Trim MP4";
            GifButton.Content = "Export GIF";
            ShowOutputButton.Content = "Show in Folder";
        }

        if (!_postProcessor.IsFfmpegAvailable)
        {
            TrimButton.IsEnabled = false;
            GifButton.IsEnabled = false;
            StatusText.Text = _language == AppLanguage.En
                ? "FFmpeg not found. Install it with: winget install Gyan.FFmpeg"
                : "FFmpeg bulunamadı. Yüklemek için: winget install Gyan.FFmpeg";
        }
    }

    private async void Trim_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseTimeRange(out var start, out var end))
        {
            return;
        }

        var dir = Path.GetDirectoryName(_inputFilePath) ?? string.Empty;
        var baseName = Path.GetFileNameWithoutExtension(_inputFilePath);
        var outPath = Path.Combine(dir, $"{baseName}_trimmed_{DateTime.Now:HHmmss}.mp4");

        await RunOperationAsync(async () =>
        {
            await _postProcessor.TrimAsync(_inputFilePath, outPath, start, end);
            return outPath;
        });
    }

    private async void ExportGif_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseTimeRange(out var start, out var end))
        {
            return;
        }

        var dir = Path.GetDirectoryName(_inputFilePath) ?? string.Empty;
        var baseName = Path.GetFileNameWithoutExtension(_inputFilePath);
        var outPath = Path.Combine(dir, $"{baseName}_{DateTime.Now:HHmmss}.gif");
        var fps = GifFpsBox.SelectedItem is int f ? f : 12;
        var width = GifWidthBox.SelectedItem is int w ? w : 720;

        await RunOperationAsync(async () =>
        {
            await _postProcessor.ExportGifAsync(_inputFilePath, outPath, start, end, fps, width);
            return outPath;
        });
    }

    private async Task RunOperationAsync(Func<Task<string>> operation)
    {
        TrimButton.IsEnabled = false;
        GifButton.IsEnabled = false;
        StatusText.Text = _language == AppLanguage.En ? "Processing with FFmpeg..." : "FFmpeg ile işleniyor...";

        try
        {
            _lastOutputPath = await operation();
            ShowOutputButton.IsEnabled = true;
            StatusText.Text = _language == AppLanguage.En
                ? $"Completed: {_lastOutputPath}"
                : $"Tamamlandı: {_lastOutputPath}";
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
        }
        finally
        {
            TrimButton.IsEnabled = _postProcessor.IsFfmpegAvailable;
            GifButton.IsEnabled = _postProcessor.IsFfmpegAvailable;
        }
    }

    private bool TryParseTimeRange(out TimeSpan start, out TimeSpan end)
    {
        start = TimeSpan.Zero;
        end = TimeSpan.Zero;

        if (!TimeSpan.TryParse(StartTimeBox.Text.Trim(), CultureInfo.InvariantCulture, out start) ||
            !TimeSpan.TryParse(EndTimeBox.Text.Trim(), CultureInfo.InvariantCulture, out end) ||
            start < TimeSpan.Zero ||
            end <= start)
        {
            StatusText.Text = _language == AppLanguage.En
                ? "Enter valid times (HH:mm:ss) where End > Start."
                : "Geçerli saat aralığı girin (SS:dd:ss), Bitiş > Başlangıç olmalıdır.";
            return false;
        }

        return true;
    }

    private void ShowOutput_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastOutputPath) || !File.Exists(_lastOutputPath))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{_lastOutputPath}\"",
            UseShellExecute = true
        });
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
