using System.Text;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.IO;

/// <summary>Reads one station file, line by line.</summary>
public static class StationFileReader
{
    /// <summary>How many lines are held back to decide which station the file belongs to.</summary>
    private const int SampleSize = 100;

    /// <summary>
    /// Returns one result per line after the header. The path is checked at once; the file is
    /// opened when the caller starts looping, so that is when problems with the file appear.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The path is null, empty or only whitespace. This is a bug in the caller, not a bad file:
    /// text typed by the user must be checked before it gets here.
    /// </exception>
    /// <exception cref="StationFileException">
    /// The file is missing, cannot be read, or has the wrong header.
    /// </exception>
    public static IEnumerable<ParseResult> Read(string path)
    {
        // Not an iterator itself, so this check runs at the call and not at the first loop step.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return ReadLines(path);
    }

    private static IEnumerable<ParseResult> ReadLines(string path)
    {
        using var file = Open(path);
        var reader = new BoundedLineReader(file, StationFileFormat.MaxLineLength);

        var header = ReadLine(reader, path) ?? throw new StationFileException(path, $"The file '{path}' is empty: it has no header.");
        
        if (header.Trim() != StationFileFormat.Header)
        {
            throw new StationFileException(
                path, $"The file '{path}' has the wrong header. Expected '{StationFileFormat.Header}'.");
        }

        var sample = new List<string>(SampleSize);
        while (sample.Count < SampleSize && ReadLine(reader, path) is { } line)
        {
            sample.Add(line);
        }
        var stationId = StationIdDetector.Detect(sample);

        long lineNumber = 1; // the header
        foreach (var line in sample)
        {
            yield return Parse(line);
        }
        while (ReadLine(reader, path) is { } line)
        {
            yield return Parse(line);
        }

        ParseResult Parse(string line)
        {
            var result = LineParser.Parse(line, ++lineNumber, stationId);
            // If the sample held no usable id, the first accepted reading decides.
            stationId ??= result.Reading?.StationId;
            return result;
        }
    }

    private static StreamReader Open(string path)
    {
        try
        {
            return new StreamReader(path, Encoding.UTF8);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new StationFileException(path, $"The file '{path}' does not exist.", e);
        }
        catch (Exception e) when (IsReadFailure(e))
        {
            throw new StationFileException(path, $"The file '{path}' cannot be opened: {e.Message}", e);
        }
    }

    // Separate method because C# does not allow "yield return" inside try/catch.
    private static string? ReadLine(BoundedLineReader reader, string path)
    {
        try
        {
            return reader.ReadLine();
        }
        catch (Exception e) when (IsReadFailure(e))
        {
            throw new StationFileException(path, $"The file '{path}' cannot be read: {e.Message}", e);
        }
    }

    // Only failures caused by the file system. ArgumentException is left out on purpose: the path
    // was checked in Read, so one here would be a bug, and a bug must not look like a bad file.
    private static bool IsReadFailure(Exception e) =>
        e is IOException or UnauthorizedAccessException or NotSupportedException;
}
