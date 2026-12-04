using System.Diagnostics;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.IO;

/// <summary>Imports files one after another. An unusable file does not stop the others.</summary>
public sealed class StationFileImporter
{
    private readonly Action<Reading> _onAccepted;
    private readonly Action<Rejection> _onRejected;

    /// <param name="onAccepted">What to do with each reading, for example add it to a store.</param>
    /// <param name="onRejected">What to do with each rejected line, for example log it.</param>
    public StationFileImporter(Action<Reading> onAccepted, Action<Rejection> onRejected)
    {
        ArgumentNullException.ThrowIfNull(onAccepted);
        ArgumentNullException.ThrowIfNull(onRejected);
        _onAccepted = onAccepted;
        _onRejected = onRejected;
    }

    /// <summary>Returns one result per path, in the same order.</summary>
    /// <exception cref="ArgumentException">
    /// A path is null, empty or only whitespace. Thrown before any file is imported, so a bug in
    /// the caller has no half-done effects.
    /// </exception>
    public IReadOnlyList<FileImportResult> Import(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var list = paths.ToList();
        if (list.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Every path must be non-empty text.", nameof(paths));
        }
        return [.. list.Select(ImportFile)];
    }

    private FileImportResult ImportFile(string path)
    {
        var started = Stopwatch.GetTimestamp();
        long accepted = 0;
        var rejected = new Dictionary<ProblemKind, long>();
        string? error = null;
        try
        {
            // The reader yields one line at a time and nothing here keeps the lines, so memory
            // use does not grow with the size of the file (FR-I1).
            foreach (var result in StationFileReader.Read(path))
            {
                if (result.IsAccepted)
                {
                    accepted++;
                    _onAccepted(result.Reading);
                }
                else
                {
                    rejected[result.Rejection.Kind] = rejected.GetValueOrDefault(result.Rejection.Kind) + 1;
                    _onRejected(result.Rejection);
                }
            }
        }
        catch (StationFileException e)
        {
            // Readings delivered before a failure in mid-file are kept: each one is valid.
            error = e.Message;
        }
        return new FileImportResult(path, accepted, rejected, Stopwatch.GetElapsedTime(started), error);
    }
}
