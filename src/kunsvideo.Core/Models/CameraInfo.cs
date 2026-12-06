namespace kunsvideo.Core.Models;

/// <summary>
/// Describes an available video capture (webcam) device.
/// </summary>
public sealed record CameraInfo(string DeviceName, string FriendlyName);
