using WeatherPipeline.Core.Logging;

namespace WeatherPipeline.App;

/// <summary>A text file for log entries. Each start of the app begins a new one.</summary>
internal sealed class LogFile : IDisposable
{
    private readonly TextWriter _writer;

    private LogFile(TextWriter writer) => _writer = writer;

    /// <summary>
    /// Opens the file. If that is impossible, for example because another copy of the app is using
    /// it, says so and returns a log that keeps nothing: the app is still useful without a log.
    /// </summary>
    public static LogFile Open(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            return new LogFile(new StreamWriter(fullPath));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"There will be no log file: {e.Message}");
            return new LogFile(TextWriter.Null);
        }
    }

    /// <summary>
    /// Warnings come in thousands, so they are collected and written in blocks. Every other entry
    /// is written at once, together with the warnings before it.
    /// </summary>
    public void Write(LogEntry entry)
    {
        _writer.WriteLine(entry);
        if (entry.Severity != LogSeverity.Warning)
        {
            _writer.Flush();
        }
    }

    public void Dispose() => _writer.Dispose();
}
