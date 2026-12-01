namespace WeatherPipeline.Core.Models;

/// <summary>One reading may break several rules, so the rule name is part of the key.</summary>
public readonly record struct AlertKey(string StationId, DateTimeOffset Timestamp, string RuleName);
