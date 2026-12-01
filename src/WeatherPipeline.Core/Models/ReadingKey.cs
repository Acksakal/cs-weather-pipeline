namespace WeatherPipeline.Core.Models;

/// <summary>A station has at most one reading per moment in time.</summary>
/// <remarks>A record struct gets value equality and a hash code for free, as a dictionary key needs.</remarks>
public readonly record struct ReadingKey(string StationId, DateTimeOffset Timestamp);
