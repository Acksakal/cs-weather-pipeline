namespace WeatherPipeline.Core.Reports;

/// <summary>One row of <see cref="DailyTemperatureReport"/>.</summary>
/// <param name="StationId">The station.</param>
/// <param name="Day">The UTC day.</param>
/// <param name="HighestC">Highest temperature of that day.</param>
/// <param name="LowestC">Lowest temperature of that day.</param>
public sealed record DailyTemperature(string StationId, DateOnly Day, double HighestC, double LowestC);
