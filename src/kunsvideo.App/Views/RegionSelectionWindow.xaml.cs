using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using kunsvideo.Core.Models;

namespace kunsvideo.App.Views;

/// <summary>
/// Full-monitor translucent overlay allowing drag-to-select screen region capture.
/// </summary>
public partial class RegionSelectionWindow : Window
{
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const int MinimumDimensionPx = 64;

    private readonly DisplayInfo _targetDisplay;
    private Point? _dragStart;
    private bool _isDragging;

    public CaptureRegion? SelectedRegion { get; private set; }

    public RegionSelectionWindow(DisplayInfo targetDisplay)
    {
        _targetDisplay = targetDisplay ?? throw new ArgumentNullException(nameof(targetDisplay));
        InitializeComponent();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        if (_targetDisplay.Width > 0 && _targetDisplay.Height > 0)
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
            DialogResult = false;
            Close();
        }
    }

    private void Window_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void SelectionCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(SelectionCanvas);
        _isDragging = true;
        SelectionCanvas.CaptureMouse();

        UpdateSelectionVisual(_dragStart.Value, _dragStart.Value);
        SelectionRectangle.Visibility = Visibility.Visible;
        DimensionsBadge.Visibility = Visibility.Visible;
    }

    private void SelectionCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging || _dragStart is null)
        {
            return;
        }

        UpdateSelectionVisual(_dragStart.Value, e.GetPosition(SelectionCanvas));
    }

    private void SelectionCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging || _dragStart is null)
        {
            return;
        }

        _isDragging = false;
        SelectionCanvas.ReleaseMouseCapture();

        var region = ComputePhysicalRegion(_dragStart.Value, e.GetPosition(SelectionCanvas));
        if (region.Width < MinimumDimensionPx || region.Height < MinimumDimensionPx)
        {
            SelectionRectangle.Visibility = Visibility.Collapsed;
            DimensionsBadge.Visibility = Visibility.Collapsed;
            InstructionText.Text = $"Seçilen alan en az {MinimumDimensionPx}x{MinimumDimensionPx} px olmalıdır (İptal: ESC)";
            return;
        }

        SelectedRegion = region;
        DialogResult = true;
        Close();
    }

    private void UpdateSelectionVisual(Point start, Point end)
    {
        var left = Math.Min(start.X, end.X);
        var top = Math.Min(start.Y, end.Y);
        var width = Math.Abs(end.X - start.X);
        var height = Math.Abs(end.Y - start.Y);

        Canvas.SetLeft(SelectionRectangle, left);
        Canvas.SetTop(SelectionRectangle, top);
        SelectionRectangle.Width = width;
        SelectionRectangle.Height = height;

        var phys = ComputePhysicalRegion(start, end);
        DimensionsText.Text = $"{phys.Width} x {phys.Height} px";
        Canvas.SetLeft(DimensionsBadge, left);
        Canvas.SetTop(DimensionsBadge, Math.Max(4, top - 28));
    }

    private CaptureRegion ComputePhysicalRegion(Point start, Point end)
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var leftDip = Math.Max(0, Math.Min(start.X, end.X));
        var topDip = Math.Max(0, Math.Min(start.Y, end.Y));
        var widthDip = Math.Abs(end.X - start.X);
        var heightDip = Math.Abs(end.Y - start.Y);

        var leftPx = (int)Math.Round(leftDip * dpi.DpiScaleX);
        var topPx = (int)Math.Round(topDip * dpi.DpiScaleY);
        var widthPx = ((int)Math.Round(widthDip * dpi.DpiScaleX)) & ~1;
        var heightPx = ((int)Math.Round(heightDip * dpi.DpiScaleY)) & ~1;

        if (_targetDisplay.Width > 0 && _targetDisplay.Height > 0)
        {
            leftPx = Math.Clamp(leftPx, 0, Math.Max(0, _targetDisplay.Width - 2));
            topPx = Math.Clamp(topPx, 0, Math.Max(0, _targetDisplay.Height - 2));
            widthPx = Math.Min(widthPx, (_targetDisplay.Width - leftPx) & ~1);
            heightPx = Math.Min(heightPx, (_targetDisplay.Height - topPx) & ~1);
        }

        return new CaptureRegion(leftPx, topPx, Math.Max(0, widthPx), Math.Max(0, heightPx));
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
