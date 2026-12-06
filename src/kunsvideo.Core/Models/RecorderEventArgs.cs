namespace kunsvideo.Core.Models;

public sealed class RecordingCompletedEventArgs : EventArgs
{
    public RecordingCompletedEventArgs(string filePath)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }
}

public sealed class RecordingFailedEventArgs : EventArgs
{
    public RecordingFailedEventArgs(string errorMessage)
    {
        ErrorMessage = errorMessage;
    }

    public string ErrorMessage { get; }
}

public sealed class RecordingStatusChangedEventArgs : EventArgs
{
    public RecordingStatusChangedEventArgs(RecordingState state)
    {
        State = state;
    }

    public RecordingState State { get; }
}

public sealed class AudioLevelEventArgs : EventArgs
{
    public AudioLevelEventArgs(double level)
    {
        Level = Math.Clamp(level, 0.0, 1.0);
    }

    public double Level { get; }
}
