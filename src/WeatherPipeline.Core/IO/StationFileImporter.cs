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
    public IReadOnlyList<FileImportResult> Import(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return [.. paths.Select(ImportFile)];
    }

    private FileImportResult ImportFile(string path)
    {
        long accepted = 0;
        long rejected = 0;
        try
        {
            foreach (var result in StationFileReader.Read(path))
            {
                if (result.IsAccepted)
                {
                    accepted++;
                    _onAccepted(result.Reading);
                }
                else
                {
                    rejected++;
                    _onRejected(result.Rejection);
                }
            }
            return new FileImportResult(path, accepted, rejected, Error: null);
        }
        catch (StationFileException e)
        {
            // Readings delivered before a failure in mid-file are kept: each one is valid.
            return new FileImportResult(path, accepted, rejected, e.Message);
        }
    }
}
