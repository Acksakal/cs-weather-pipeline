using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Reports;

/// <summary>Which stations broke each alert rule most often (FR-R4).</summary>
public static class TopRuleBreakersReport
{
    /// <returns>
    /// Per broken rule, the station with the most alerts. If several stations share the highest
    /// count, each gets a row. Ordered by rule name, then station id.
    /// </returns>
    public static IReadOnlyList<TopRuleBreaker> Create(IEnumerable<Alert> alerts)
    {
        ArgumentNullException.ThrowIfNull(alerts);
        return alerts
            .GroupBy(alert => alert.RuleName)
            .SelectMany(TopStations)
            .OrderBy(row => row.RuleName, StringComparer.Ordinal)
            .ThenBy(row => row.StationId, StringComparer.Ordinal)
            .ToList();
    }

    private static IEnumerable<TopRuleBreaker> TopStations(IGrouping<string, Alert> rule)
    {
        var counts = rule.CountBy(alert => alert.StationId).ToList();
        // MaxBy would return only one of several tied stations. A group is never empty, so Max is safe.
        var highest = counts.Max(station => station.Value);
        return counts
            .Where(station => station.Value == highest)
            .Select(station => new TopRuleBreaker(rule.Key, station.Key, station.Value));
    }
}
