using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Reports;

/// <summary>The windiest readings across all stations (FR-R3).</summary>
public static class WindiestReadingsReport
{
    /// <param name="readings">The readings to rank.</param>
    /// <param name="count">How many to return, at least 1. If there are fewer readings, all are returned.</param>
    /// <returns>Windiest first. Equal winds are ordered by time, then station id.</returns>
    public static IReadOnlyList<Reading> Create(IEnumerable<Reading> readings, int count)
    {
        ArgumentNullException.ThrowIfNull(readings);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        return readings
            .OrderByDescending(reading => reading.WindSpeedMs)
            .ThenBy(reading => reading.Timestamp)
            .ThenBy(reading => reading.StationId, StringComparer.Ordinal)
            .Take(count)
            .ToList();
    }
}
