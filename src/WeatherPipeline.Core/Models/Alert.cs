namespace WeatherPipeline.Core.Models;

/// <summary>Says which station broke which rule, when, and why.</summary>
public sealed record Alert
{
    public Alert(string stationId, DateTimeOffset timestamp, string ruleName, string reason)
    {
        StationId = Guard.StationId(stationId, nameof(stationId));
        Timestamp = Guard.Utc(timestamp, nameof(timestamp));
        RuleName = Guard.NotBlank(ruleName, nameof(ruleName));
        Reason = Guard.NotBlank(reason, nameof(reason));
    }

    public string StationId { get; }
    public DateTimeOffset Timestamp { get; }

    /// <summary>The rule's name rather than a rule object: an alert only records what happened.</summary>
    public string RuleName { get; }
    public string Reason { get; }

    /// <summary>Identifies this alert in storage.</summary>
    public AlertKey Key => new(StationId, Timestamp, RuleName);
}
