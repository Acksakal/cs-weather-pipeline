using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Reports;

/// <summary>Highest and lowest temperature per station per UTC day (FR-R2).</summary>
public static class DailyTemperatureReport
{
    /// <returns>One row per station and day that has readings, by station id, then day.</returns>
    public static IReadOnlyList<DailyTemperature> Create(IEnumerable<Reading> readings)
    {
        ArgumentNullException.ThrowIfNull(readings);
        return readings
            .GroupBy(
                reading => (reading.StationId, Day: DateOnly.FromDateTime(reading.Timestamp.UtcDateTime)),
                reading => reading.TemperatureC)
            .Select(group => new DailyTemperature(group.Key.StationId, group.Key.Day, group.Max(), group.Min()))
            .OrderBy(row => row.StationId, StringComparer.Ordinal)
            .ThenBy(row => row.Day)
            .ToList();
    }
}
