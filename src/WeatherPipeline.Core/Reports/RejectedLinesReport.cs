using WeatherPipeline.Core.IO;

namespace WeatherPipeline.Core.Reports;

/// <summary>Rejected lines per file, grouped by kind of problem (FR-R5).</summary>
public static class RejectedLinesReport
{
    /// <param name="results">
    /// The import summaries. They already hold the counts, so the rejected lines need not be kept.
    /// </param>
    /// <returns>
    /// Six rows per file, one for every kind, zeros included, by file path, then kind. If a path
    /// occurs in several summaries, its counts are added.
    /// </returns>
    public static IReadOnlyList<RejectedLineCount> Create(IEnumerable<FileImportResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        return results
            .SelectMany(result => result.RejectedByKind, (result, entry) => (result.FilePath, Kind: entry.Key, Count: entry.Value))
            .GroupBy(entry => (entry.FilePath, entry.Kind), entry => entry.Count)
            .Select(group => new RejectedLineCount(group.Key.FilePath, group.Key.Kind, group.Sum()))
            .OrderBy(row => row.FilePath, StringComparer.Ordinal)
            .ThenBy(row => row.Kind)
            .ToList();
    }
}
