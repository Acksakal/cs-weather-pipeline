using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Reports;

/// <summary>Readings per station per UTC hour of the day, over all days together (FR-R6).</summary>
public static class HourlyReadingsReport
{
    private const int HoursPerDay = 24;

    /// <returns>24 rows per station, hours without readings included, by station id, then hour.</returns>
    public static IReadOnlyList<HourlyReadingCount> Create(IEnumerable<Reading> readings)
    {
        ArgumentNullException.ThrowIfNull(readings);
        return readings
            .GroupBy(reading => reading.StationId, reading => reading.Timestamp.UtcDateTime.Hour)
            .OrderBy(station => station.Key, StringComparer.Ordinal)
            .SelectMany(AllHours)
            .ToList();
    }

    private static IEnumerable<HourlyReadingCount> AllHours(IGrouping<string, int> station)
    {
        var counts = station.CountBy(hour => hour).ToDictionary();
        return Enumerable.Range(0, HoursPerDay)
            .Select(hour => new HourlyReadingCount(station.Key, hour, counts.GetValueOrDefault(hour)));
    }
}
