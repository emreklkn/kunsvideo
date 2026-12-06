namespace kunsvideo.Core.Models;

/// <summary>
/// Describes an available audio capture (microphone) or loopback (system output) device.
/// </summary>
public sealed record AudioDeviceInfo(
    string DeviceName,
    string FriendlyName,
    bool IsInput,
    bool IsDefault = false);
