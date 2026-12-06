using System.Windows;
using System.Windows.Input;

namespace kunsvideo.App.Views;

/// <summary>
/// Displays a centered 3-2-1 countdown badge before recording starts.
/// </summary>
public partial class CountdownWindow : Window
{
    private readonly CancellationTokenSource _cts = new();

    public CountdownWindow()
    {
        InitializeComponent();
    }

    public async Task<bool> RunCountdownAsync(int seconds = 3)
    {
        Show();
        Activate();

        try
        {
            for (var i = seconds; i >= 1; i--)
            {
                CountText.Text = i.ToString();
                await Task.Delay(1000, _cts.Token);
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            Close();
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _cts.Cancel();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        if (!_cts.IsCancellationRequested)
        {
            _cts.Cancel();
        }

        _cts.Dispose();
        base.OnClosed(e);
    }
}
