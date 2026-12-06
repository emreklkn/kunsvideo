using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Serilog;

namespace kunsvideo.App.Services;

/// <summary>
/// Registers system-wide Win32 global hotkeys (Ctrl+Shift+R, Ctrl+Shift+P) on a WPF window.
/// </summary>
public sealed class GlobalHotkeyService : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_NOREPEAT = 0x4000;
    private const uint VK_R = 0x52;
    private const uint VK_P = 0x50;
    private const int HotkeyIdStartStop = 1001;
    private const int HotkeyIdPauseResume = 1002;

    private readonly ILogger _logger = Log.ForContext<GlobalHotkeyService>();
    private HwndSource? _hwndSource;
    private nint _hwnd;
    private bool _registeredStartStop;
    private bool _registeredPauseResume;

    public event EventHandler? StartStopRequested;
    public event EventHandler? PauseResumeRequested;

    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        _hwnd = handle;
        _hwndSource = HwndSource.FromHwnd(handle);
        _hwndSource?.AddHook(WndProc);

        _registeredStartStop = RegisterHotKey(_hwnd, HotkeyIdStartStop, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, VK_R);
        if (!_registeredStartStop)
        {
            _logger.Warning("Could not register global hotkey Ctrl+Shift+R (Error={Error}).", Marshal.GetLastWin32Error());
        }

        _registeredPauseResume = RegisterHotKey(_hwnd, HotkeyIdPauseResume, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, VK_P);
        if (!_registeredPauseResume)
        {
            _logger.Warning("Could not register global hotkey Ctrl+Shift+P (Error={Error}).", Marshal.GetLastWin32Error());
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY)
        {
            var id = wParam.ToInt32();
            if (id == HotkeyIdStartStop)
            {
                handled = true;
                StartStopRequested?.Invoke(this, EventArgs.Empty);
            }
            else if (id == HotkeyIdPauseResume)
            {
                handled = true;
                PauseResumeRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_hwndSource is not null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource = null;
        }

        if (_hwnd != IntPtr.Zero)
        {
            if (_registeredStartStop)
            {
                UnregisterHotKey(_hwnd, HotkeyIdStartStop);
                _registeredStartStop = false;
            }

            if (_registeredPauseResume)
            {
                UnregisterHotKey(_hwnd, HotkeyIdPauseResume);
                _registeredPauseResume = false;
            }

            _hwnd = IntPtr.Zero;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
