using System.Runtime.ExceptionServices;
using WeatherPipeline.Core.IO;

namespace WeatherPipeline.Core.Processing;

/// <summary>
/// Everything the two concurrent importers have in common. They differ only in where the work
/// runs, which is <see cref="RunAll"/>.
/// </summary>
/// <remarks>
/// One file is always read by one thread, so its readings are delivered in order. Readings of
/// different files are delivered at the same time, so the handlers must be thread-safe.
/// </remarks>
public abstract class ConcurrentImporter : IStationFileImporter
{
    private readonly StationFileImporter _fileImporter;

    /// <param name="fileImporter">Imports each single file. Used by several threads at once.</param>
    private protected ConcurrentImporter(StationFileImporter fileImporter)
    {
        ArgumentNullException.ThrowIfNull(fileImporter);
        _fileImporter = fileImporter;
    }

    /// <inheritdoc/>
    public IReadOnlyList<FileImportResult> Import(IEnumerable<string> paths, CancellationToken cancellation = default)
    {
        var files = StationFileImporter.CheckPaths(paths);
        var results = new FileImportResult[files.Count]; // each thread writes only its own elements
        ExceptionDispatchInfo? failure = null;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation);

        void ImportFile(int index)
        {
            try
            {
                results[index] = _fileImporter.ImportFile(files[index], stop.Token);
            }
            catch (Exception e)
            {
                // A bad file never gets here, so this is a bug, for example in a handler. Left
                // alone it would end the whole process. The first one is kept for the caller, and
                // the other files stop.
                Interlocked.CompareExchange(ref failure, ExceptionDispatchInfo.Capture(e), null);
                stop.Cancel();
            }
        }

        RunAll(files.Count, ImportFile);

        failure?.Throw(); // on the caller's thread, as a one-at-a-time import would
        return results;
    }

    /// <summary>
    /// Calls the work once for each number from 0 to count - 1, several at a time, and returns
    /// when all are done. The work never throws.
    /// </summary>
    private protected abstract void RunAll(int count, Action<int> work);
}
