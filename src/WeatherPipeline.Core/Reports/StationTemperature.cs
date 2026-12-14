namespace WeatherPipeline.Core.Reports;

/// <summary>One row of <see cref="StationTemperatureReport"/>.</summary>
public sealed record StationTemperature(string StationId, double AverageC, double MinimumC, double MaximumC);
