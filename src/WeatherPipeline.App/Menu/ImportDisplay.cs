using WeatherPipeline.Core.Processing;

namespace WeatherPipeline.App.Menu;

/// <summary>
/// Shows a progress figure that is updated in place, and normal lines above it. Lines may come
/// from several threads.
/// </summary>
internal sealed class ImportDisplay : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    private readonly Lock _lock = new(); // the console is shared by the import threads and the timer
    private readonly ImportProgress _progress;
    private readonly Timer _timer;
    private int _shownLength;
    private bool _isFinished;

    public ImportDisplay(ImportProgress progress)
    {
        _progress = progress;
        _timer = new Timer(_ => Update(), null, Interval, Interval);
    }

    public void WriteLine(string text)
    {
        lock (_lock)
        {
            Erase();
            Console.WriteLine(text);
        }
    }

    /// <summary>Stops updating and prints the final figure.</summary>
    public void Dispose()
    {
        _timer.Dispose();
        lock (_lock)
        {
            _isFinished = true; // the timer may be just about to call Update
            Erase();
            Console.WriteLine($"Lines processed: {_progress.Lines:N0}");
        }
    }

    private void Update()
    {
        lock (_lock)
        {
            // In a file, the updates would all stay visible.
            if (_isFinished || Console.IsOutputRedirected)
            {
                return;
            }
            var text = $"Lines processed: {_progress.Lines:N0}";
            Console.Write("\r" + text);
            _shownLength = text.Length;
        }
    }

    private void Erase()
    {
        if (_shownLength > 0)
        {
            Console.Write("\r" + new string(' ', _shownLength) + "\r");
            _shownLength = 0;
        }
    }
}
