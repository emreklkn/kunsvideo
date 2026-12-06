using System.Runtime.InteropServices;

namespace kunsvideo.Core.Services;

/// <summary>
/// Queries physical monitor bounds and primary flags from Win32 user32.dll.
/// </summary>
internal static class Win32MonitorHelper
{
    private const int CCHDEVICENAME = 32;
    private const uint MONITORINFOF_PRIMARY = 1;

    internal sealed record MonitorBounds(
        string DeviceName,
        int Left,
        int Top,
        int Width,
        int Height,
        bool IsPrimary);

    public static Dictionary<string, MonitorBounds> GetMonitors()
    {
        var result = new Dictionary<string, MonitorBounds>(StringComparer.OrdinalIgnoreCase);

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr _, ref RECT _, IntPtr _) =>
        {
            var info = new MONITORINFOEXW
            {
                cbSize = Marshal.SizeOf<MONITORINFOEXW>()
            };

            if (GetMonitorInfoW(hMonitor, ref info))
            {
                var width = info.rcMonitor.Right - info.rcMonitor.Left;
                var height = info.rcMonitor.Bottom - info.rcMonitor.Top;
                var isPrimary = (info.dwFlags & MONITORINFOF_PRIMARY) != 0;
                result[info.szDevice] = new MonitorBounds(
                    info.szDevice,
                    info.rcMonitor.Left,
                    info.rcMonitor.Top,
                    width,
                    height,
                    isPrimary);
            }

            return true;
        }, IntPtr.Zero);

        return result;
    }

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(
        IntPtr hdc,
        IntPtr lprcClip,
        MonitorEnumProc lpfnEnum,
        IntPtr dwData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFOEXW lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEXW
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCHDEVICENAME)]
        public string szDevice;
    }
}
