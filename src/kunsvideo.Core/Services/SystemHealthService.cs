using System.Runtime.InteropServices;

namespace kunsvideo.Core.Services;

/// <summary>
/// Result of verifying Windows Media Foundation availability.
/// </summary>
public sealed record SystemHealthResult(bool IsMediaFoundationAvailable, string? WarningMessage);

/// <summary>
/// Checks OS runtime prerequisites (Media Foundation) and available disk space.
/// </summary>
public static class SystemHealthService
{
    public const long MinimumFreeSpaceBytes = 100L * 1024 * 1024;

    public static SystemHealthResult CheckMediaFoundation()
    {
        var mfPlatLoaded = TryLoadSystemDll("mfplat.dll");
        var mfReadWriteLoaded = TryLoadSystemDll("mfreadwrite.dll");

        if (mfPlatLoaded && mfReadWriteLoaded)
        {
            return new SystemHealthResult(true, null);
        }

        return new SystemHealthResult(
            false,
            "Windows Media Foundation bileşenleri eksik görünüyor. Windows N/KN sürümü kullanıyorsanız 'Media Feature Pack' yüklemeniz gerekir.");
    }

    public static long? GetAvailableFreeSpaceBytes(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            var fullPath = Path.GetFullPath(path);
            var root = Path.GetPathRoot(fullPath);
            if (string.IsNullOrWhiteSpace(root) || root.StartsWith(@"\\", StringComparison.Ordinal))
            {
                return null;
            }

            var drive = new DriveInfo(root);
            return drive.IsReady ? drive.AvailableFreeSpace : null;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool TryLoadSystemDll(string dllName)
    {
        if (!NativeLibrary.TryLoad(dllName, out var handle))
        {
            return false;
        }

        NativeLibrary.Free(handle);
        return true;
    }
}
