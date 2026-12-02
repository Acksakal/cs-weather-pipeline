namespace WeatherPipeline.Core.Models;

/// <summary>An inclusive range of allowed values.</summary>
public readonly record struct ValueRange(double Min, double Max)
{
    /// <summary>False for NaN, because every comparison with NaN is false.</summary>
    public bool Contains(double value) => value >= Min && value <= Max;
}
