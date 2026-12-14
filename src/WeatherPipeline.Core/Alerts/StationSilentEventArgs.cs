namespace WeatherPipeline.Core.Alerts;

/// <summary>A station sent nothing for longer than the threshold, and has now sent a reading again.</summary>
public sealed class StationSilentEventArgs : EventArgs
{
    public StationSilentEventArgs(string stationId, DateTimeOffset lastSeen, DateTimeOffset resumedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stationId);
        if (resumedAt <= lastSeen)
        {
            throw new ArgumentException("The station must resume after it was last seen.", nameof(resumedAt));
        }
        StationId = stationId;
        LastSeen = lastSeen;
        ResumedAt = resumedAt;
    }

    public string StationId { get; }

    /// <summary>Time of the reading before the silence.</summary>
    public DateTimeOffset LastSeen { get; }

    /// <summary>Time of the reading that ended the silence.</summary>
    public DateTimeOffset ResumedAt { get; }

    public TimeSpan Gap => ResumedAt - LastSeen;
}
