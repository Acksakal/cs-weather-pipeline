namespace WeatherPipeline.Core.Logging;

/// <summary>Adds the time to messages and passes them on. Safe to use from many threads at once.</summary>
public sealed class Logger
{
    private readonly Lock _lock = new();
    private readonly Action<LogEntry> _write;
    private readonly TimeProvider _clock;

    /// <param name="write">
    /// Where entries go: a file, a list, the console. Called for one entry at a time, so it need
    /// not be thread-safe itself.
    /// </param>
    /// <param name="clock">The source of the time. The default is the system clock.</param>
    public Logger(Action<LogEntry> write, TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(write);
        _write = write;
        _clock = clock ?? TimeProvider.System;
    }

    public void Info(string message) => Log(LogSeverity.Info, message);

    public void Warning(string message) => Log(LogSeverity.Warning, message);

    public void Error(string message) => Log(LogSeverity.Error, message);

    public void Log(LogSeverity severity, string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lock (_lock)
        {
            // The time is taken inside the lock, so entries are written in the order of their times.
            _write(new LogEntry(_clock.GetUtcNow(), severity, message));
        }
    }
}
