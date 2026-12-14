using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Reports;

/// <summary>Average, minimum and maximum temperature per station (FR-R1).</summary>
public static class StationTemperatureReport
{
    /// <returns>One row per station, by station id.</returns>
    public static IReadOnlyList<StationTemperature> Create(IEnumerable<Reading> readings)
    {
        ArgumentNullException.ThrowIfNull(readings);
        return readings
            .GroupBy(reading => reading.StationId, reading => reading.TemperatureC)
            .Select(station => new StationTemperature(
                station.Key,
                // Adding doubles in another order can change the last digit. Sorting first makes
                // the average depend only on the values, not on the order they were stored in.
                station.Order().Average(),
                station.Min(),
                station.Max()))
            .OrderBy(row => row.StationId, StringComparer.Ordinal)
            .ToList();
    }
}
