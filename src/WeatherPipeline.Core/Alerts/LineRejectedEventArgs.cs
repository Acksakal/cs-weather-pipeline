using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.Alerts;

/// <summary>A line could not be turned into a reading.</summary>
public sealed class LineRejectedEventArgs : EventArgs
{
    public LineRejectedEventArgs(Rejection rejection)
    {
        ArgumentNullException.ThrowIfNull(rejection);
        Rejection = rejection;
    }

    public Rejection Rejection { get; }
}
