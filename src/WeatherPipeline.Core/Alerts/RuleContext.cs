using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Alerts;

/// <summary>What a rule may look at: the new reading and the station's reading before it.</summary>
/// <param name="Current">The reading that has just been accepted.</param>
/// <param name="Previous">The station's previous accepted reading, or null if this is its first.</param>
/// <remarks>
/// A struct, because one is made for every accepted reading and it lives only while the rules run.
/// Rules that need more history can be given more fields here without changing their signature.
/// </remarks>
public readonly record struct RuleContext(Reading Current, Reading? Previous)
{
    /// <summary>Time since the previous reading, or null if there is none.</summary>
    public TimeSpan? Gap => Previous is null ? null : Current.Timestamp - Previous.Timestamp;
}
