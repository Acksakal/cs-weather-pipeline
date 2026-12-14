namespace WeatherPipeline.Core.Reports;

/// <summary>One row of <see cref="HourlyReadingsReport"/>.</summary>
/// <param name="StationId">The station.</param>
/// <param name="Hour">UTC hour of the day, 0 to 23.</param>
/// <param name="Count">Readings in that hour, over all days together.</param>
public sealed record HourlyReadingCount(string StationId, int Hour, int Count);
