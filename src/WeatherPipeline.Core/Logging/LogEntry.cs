namespace WeatherPipeline.Core.Logging;

/// <summary>One message in the log.</summary>
/// <param name="Time">When it was logged, in UTC.</param>
/// <param name="Severity">How serious it is.</param>
/// <param name="Message">What happened.</param>
public sealed record LogEntry(DateTimeOffset Time, LogSeverity Severity, string Message)
{
    /// <summary>The entry as one line of text, also if the message has line breaks.</summary>
    public override string ToString() =>
        $"{Time.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss.fff'Z'} {Severity,-7} {Message.ReplaceLineEndings(" ")}";
}
