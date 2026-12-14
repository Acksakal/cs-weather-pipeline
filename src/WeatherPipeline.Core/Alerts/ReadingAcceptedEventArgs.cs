using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Alerts;

/// <summary>A line became a valid reading.</summary>
public sealed class ReadingAcceptedEventArgs : EventArgs
{
    public ReadingAcceptedEventArgs(Reading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        Reading = reading;
    }

    public Reading Reading { get; }
}
