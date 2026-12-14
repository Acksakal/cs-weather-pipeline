using System.Diagnostics;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;
using WeatherPipeline.Core.Processing;

namespace WeatherPipeline.Core.IO;

/// <summary>Imports files one after another. An unusable file does not stop the others.</summary>
public sealed class StationFileImporter : IStationFileImporter
{
    private readonly Action<Reading> _onAccepted;
    private readonly Action<Rejection> _onRejected;
    private readonly ImportProgress? _progress;

    /// <param name="onAccepted">What to do with each reading, for example add it to a store.</param>
    /// <param name="onRejected">What to do with each rejected line, for example log it.</param>
    /// <param name="progress">Counts every line that has been handled, if given.</param>
    public StationFileImporter(
        Action<Reading> onAccepted, Action<Rejection> onRejected, ImportProgress? progress = null)
    {
        ArgumentNullException.ThrowIfNull(onAccepted);
        ArgumentNullException.ThrowIfNull(onRejected);
        _onAccepted = onAccepted;
        _onRejected = onRejected;
        _progress = progress;
    }

    /// <inheritdoc/>
    public IReadOnlyList<FileImportResult> Import(IEnumerable<string> paths, CancellationToken cancellation = default) =>
        [.. CheckPaths(paths).Select(path => ImportFile(path, cancellation))];

    /// <summary>Copies the paths and refuses blank ones.</summary>
    internal static IReadOnlyList<string> CheckPaths(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var list = paths.ToList();
        if (list.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Every path must be non-empty text.", nameof(paths));
        }
        return list;
    }

    /// <summary>
    /// Imports one file. All its working data is in local variables, so several threads can
    /// import different files at once, if the handlers allow it.
    /// </summary>
    internal FileImportResult ImportFile(string path, CancellationToken cancellation)
    {
        if (cancellation.IsCancellationRequested)
        {
            return new FileImportResult(
                path, 0, new Dictionary<ProblemKind, long>(), TimeSpan.Zero, "The import was cancelled before this file.");
        }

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
                // Between two lines, so a reading is either fully handled or not at all.
                if (cancellation.IsCancellationRequested)
                {
                    error = "The import was cancelled.";
                    break;
                }
                if (result.IsAccepted)
                {
                    accepted++;
                    _onAccepted(result.Reading);
                }
                else
                {
                    rejected[result.Rejection.Kind] = rejected.GetValueOrDefault(result.Rejection.Kind) + 1;
                    _onRejected(result.Rejection with { FilePath = path });
                }
                _progress?.AddLine();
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
