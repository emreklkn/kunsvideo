using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using kunsvideo.Core.Models;

namespace kunsvideo.App.Views;

/// <summary>
/// Transparent topmost InkCanvas overlay for live screen drawing/annotation.
/// </summary>
public partial class AnnotationOverlayWindow : Window
{
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_SHOWWINDOW = 0x0040;

    private readonly DisplayInfo? _targetDisplay;

    public AnnotationOverlayWindow(DisplayInfo? targetDisplay)
    {
        _targetDisplay = targetDisplay;
        InitializeComponent();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        if (_targetDisplay is { Width: > 0, Height: > 0 })
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            SetWindowPos(
                hwnd,
                IntPtr.Zero,
                _targetDisplay.Left,
                _targetDisplay.Top,
                _targetDisplay.Width,
                _targetDisplay.Height,
                SWP_NOZORDER | SWP_SHOWWINDOW);
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void ColorRed_Click(object sender, RoutedEventArgs e) => SetPenColor(Color.FromRgb(239, 68, 68));
    private void ColorYellow_Click(object sender, RoutedEventArgs e) => SetPenColor(Color.FromRgb(250, 204, 21));
    private void ColorBlue_Click(object sender, RoutedEventArgs e) => SetPenColor(Color.FromRgb(59, 130, 246));
    private void ColorGreen_Click(object sender, RoutedEventArgs e) => SetPenColor(Color.FromRgb(34, 197, 94));

    private void SizeThin_Click(object sender, RoutedEventArgs e) => SetPenSize(3);
    private void SizeMedium_Click(object sender, RoutedEventArgs e) => SetPenSize(6);
    private void SizeThick_Click(object sender, RoutedEventArgs e) => SetPenSize(10);

    private void ModePen_Click(object sender, RoutedEventArgs e) =>
        DrawingCanvas.EditingMode = InkCanvasEditingMode.Ink;

    private void ModeEraser_Click(object sender, RoutedEventArgs e) =>
        DrawingCanvas.EditingMode = InkCanvasEditingMode.EraseByStroke;

    private void Clear_Click(object sender, RoutedEventArgs e) =>
        DrawingCanvas.Strokes.Clear();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void SetPenColor(Color color)
    {
        DrawingCanvas.EditingMode = InkCanvasEditingMode.Ink;
        DrawingCanvas.DefaultDrawingAttributes.Color = color;
    }

    private void SetPenSize(double size)
    {
        DrawingCanvas.DefaultDrawingAttributes.Width = size;
        DrawingCanvas.DefaultDrawingAttributes.Height = size;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);
}
