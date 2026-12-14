namespace WeatherPipeline.Core.Logging;

/// <summary>How serious a log entry is.</summary>
public enum LogSeverity
{
    /// <summary>Normal operation.</summary>
    Info,

    /// <summary>Something was skipped or looks odd, and the work goes on.</summary>
    Warning,

    /// <summary>Something could not be done.</summary>
    Error,
}
