using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Parsing;

/// <summary>Works out which station a file belongs to.</summary>
public static class StationIdDetector
{
    /// <summary>
    /// Returns the most common station id in the lines (the earliest one in a tie), or null if
    /// there is none. Trusting only the first line would let one wrong line reject the whole file.
    /// </summary>
    public static string? Detect(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        // GroupBy keeps first-seen order and MaxBy returns the first maximum.
        return lines
            .Select(line => line.Split(StationFileFormat.Separator, StringSplitOptions.TrimEntries))
            .Where(fields => fields.Length == StationFileFormat.FieldCount)
            .Select(fields => fields[0])
            .Where(id => id.Length is > 0 and <= ReadingLimits.MaxStationIdLength)
            .GroupBy(id => id)
            .MaxBy(group => group.Count())
            ?.Key;
    }
}
