using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Alerts;

/// <summary>A reading broke a rule.</summary>
public sealed class AlertRaisedEventArgs : EventArgs
{
    public AlertRaisedEventArgs(Alert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);
        Alert = alert;
    }

    public Alert Alert { get; }
}
