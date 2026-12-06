using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using kunsvideo.App.Services;
using kunsvideo.App.ViewModels;
using kunsvideo.Core.Abstractions;
using Microsoft.Win32;

namespace kunsvideo.App.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly GlobalHotkeyService _hotkeyService = new();
    private readonly IMediaPostProcessor _postProcessor;
    private AnnotationOverlayWindow? _annotationWindow;
    private System.Drawing.Icon? _generatedTrayIcon;
    private bool _isExplicitExit;

    public MainWindow(MainViewModel viewModel, IMediaPostProcessor postProcessor)
    {
        _postProcessor = postProcessor ?? throw new ArgumentNullException(nameof(postProcessor));
        InitializeComponent();
        DataContext = viewModel;
        _generatedTrayIcon = CreateTrayIcon();
        TrayIcon.Icon = _generatedTrayIcon;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hotkeyService.StartStopRequested += (_, _) =>
        {
            if (DataContext is MainViewModel vm && vm.ToggleStartStopCommand.CanExecute(null))
            {
                vm.ToggleStartStopCommand.Execute(null);
            }
        };

        _hotkeyService.PauseResumeRequested += (_, _) =>
        {
            if (DataContext is MainViewModel vm && vm.PauseResumeRecordingCommand.CanExecute(null))
            {
                vm.PauseResumeRecordingCommand.Execute(null);
            }
        };

        _hotkeyService.Attach(this);
    }

    private void Window_StateChanged(object sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized &&
            DataContext is MainViewModel vm &&
            vm.MinimizeToTray)
        {
            Hide();
        }
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isExplicitExit)
        {
            FinalizeActiveRecordingBeforeExit();
            _hotkeyService.Dispose();
            TrayIcon.Dispose();
            _generatedTrayIcon?.Dispose();
            _generatedTrayIcon = null;
        }
    }

    private void TrayIcon_DoubleClick(object sender, RoutedEventArgs e) => RestoreFromTray();

    private void TrayShow_Click(object sender, RoutedEventArgs e) => RestoreFromTray();

    private void TrayExit_Click(object sender, RoutedEventArgs e)
    {
        _isExplicitExit = true;
        FinalizeActiveRecordingBeforeExit();
        _hotkeyService.Dispose();
        TrayIcon.Dispose();
        _generatedTrayIcon?.Dispose();
        _generatedTrayIcon = null;
        Application.Current.Shutdown();
    }

    private void FinalizeActiveRecordingBeforeExit()
    {
        _annotationWindow?.Close();
        _annotationWindow = null;

        if (DataContext is MainViewModel vm && vm.CanStop && vm.StopRecordingCommand.CanExecute(null))
        {
            vm.StopRecordingCommand.Execute(null);
        }
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void SelectRegion_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || viewModel.SelectedDisplay is null)
        {
            return;
        }

        var overlay = new RegionSelectionWindow(viewModel.SelectedDisplay)
        {
            Owner = this
        };

        if (overlay.ShowDialog() == true && overlay.SelectedRegion is { } region)
        {
            viewModel.SetRegion(region);
        }
    }

    private void BrowseOutputFolder_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var dialog = new OpenFolderDialog
        {
            Title = "Çıktı Klasörünü Seçin"
        };

        if (!string.IsNullOrWhiteSpace(viewModel.OutputFolder) && Directory.Exists(viewModel.OutputFolder))
        {
            dialog.InitialDirectory = viewModel.OutputFolder;
        }

        if (dialog.ShowDialog(this) == true)
        {
            viewModel.SetOutputFolder(dialog.FolderName);
        }
    }

    private void OpenOutputFolder_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || string.IsNullOrWhiteSpace(viewModel.OutputFolder))
        {
            return;
        }

        Directory.CreateDirectory(viewModel.OutputFolder);
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{viewModel.OutputFolder}\"",
            UseShellExecute = true
        });
    }

    private void PlayLastRecording_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            PlayFile(vm.LastSavedFilePath);
        }
    }

    private void ShowLastInFolder_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            ShowFileInFolder(vm.LastSavedFilePath);
        }
    }

    private void PlayRecentRecording_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string path })
        {
            PlayFile(path);
        }
    }

    private void ShowRecentInFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string path })
        {
            ShowFileInFolder(path);
        }
    }

    private void ToggleAnnotation_Click(object sender, RoutedEventArgs e)
    {
        if (_annotationWindow is not null)
        {
            _annotationWindow.Close();
            _annotationWindow = null;
            return;
        }

        var display = (DataContext as MainViewModel)?.SelectedDisplay;
        _annotationWindow = new AnnotationOverlayWindow(display);
        _annotationWindow.Closed += (_, _) => _annotationWindow = null;
        _annotationWindow.Show();
    }

    private void TrimGifLast_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            OpenPostProcess(vm.LastSavedFilePath, vm);
        }
    }

    private void TrimGifRecent_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string path } && DataContext is MainViewModel vm)
        {
            OpenPostProcess(path, vm);
        }
    }

    private void OpenPostProcess(string? filePath, MainViewModel vm)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return;
        }

        var dialog = new PostProcessWindow(filePath, _postProcessor, vm.Language)
        {
            Owner = this
        };
        dialog.ShowDialog();
    }

    private static void PlayFile(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        });
    }

    private static void ShowFileInFolder(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        if (File.Exists(filePath))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{filePath}\"",
                UseShellExecute = true
            });
            return;
        }

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{dir}\"",
                UseShellExecute = true
            });
        }
    }

    private static System.Drawing.Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using (var bgBrush = new SolidBrush(Color.FromArgb(255, 15, 23, 42)))
        {
            g.FillEllipse(bgBrush, 1, 1, 30, 30);
        }

        using (var borderPen = new Pen(Color.FromArgb(255, 59, 130, 246), 2))
        {
            g.DrawEllipse(borderPen, 2, 2, 28, 28);
        }

        using (var dotBrush = new SolidBrush(Color.FromArgb(255, 239, 68, 68)))
        {
            g.FillEllipse(dotBrush, 10, 10, 12, 12);
        }

        return System.Drawing.Icon.FromHandle(bmp.GetHicon());
    }
}
