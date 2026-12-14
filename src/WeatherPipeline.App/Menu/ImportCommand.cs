using System.Diagnostics;
using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Logging;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Processing;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.App.Menu;

/// <summary>Imports one file, or every station file in a folder, and prints a summary.</summary>
internal sealed class ImportCommand(
    PipelinePublisher publisher,
    IStore<ReadingKey, Reading> readings,
    List<FileImportResult> importResults,
    Logger logger)
{
    private const string StationFilePattern = "*.csv";
    private const int MaxAlertsPrinted = 10;

    public void Run()
    {
        var path = Prompt.FilePath("File or folder", Defaults.DataDirectory);
        var files = FindFiles(path);
        var way = Prompt.WholeNumber("1 = one file at a time, 2 = dedicated threads, 3 = thread pool", 3, 1, 3);
        var progress = new ImportProgress();
        var importer = CreateImporter(way, progress);
        var countBefore = readings.Count;
        logger.Info($"Import of {files.Count} file(s) from {path} with {importer.GetType().Name}.");

        var started = Stopwatch.GetTimestamp();
        var results = ImportUntilCancelled(importer, files, progress);
        var duration = Stopwatch.GetElapsedTime(started);

        importResults.AddRange(results);
        PrintSummary(results);
        LogSummary(results);
        Console.WriteLine($"Files finished: {results.Count(result => result.IsComplete)} of {results.Count}, in {duration.TotalSeconds:F2} s");
        Console.WriteLine($"New readings stored: {readings.Count - countBefore:N0}");
    }

    private static IReadOnlyList<string> FindFiles(string path)
    {
        if (!Directory.Exists(path))
        {
            return [path]; // If it does not exist either, the importer reports that.
        }
        var files = Directory.GetFiles(path, StationFilePattern).Order(StringComparer.Ordinal).ToList();
        return files.Count > 0
            ? files
            : throw new UserInputException($"The folder '{path}' has no {StationFilePattern} files.");
    }

    private IStationFileImporter CreateImporter(int way, ImportProgress progress)
    {
        var fileImporter = new StationFileImporter(publisher.Accept, publisher.Reject, progress);
        return way switch
        {
            1 => fileImporter,
            2 => new ThreadImporter(fileImporter),
            _ => new PoolImporter(fileImporter),
        };
    }

    private IReadOnlyList<FileImportResult> ImportUntilCancelled(
        IStationFileImporter importer, IReadOnlyList<string> files, ImportProgress progress)
    {
        // Not disposed: Ctrl+C is handled on another thread, which could still be using it. Without
        // a timer it holds nothing that needs disposing.
        var cancellation = new CancellationTokenSource();
        void CancelImport(object? sender, ConsoleCancelEventArgs e)
        {
            e.Cancel = true; // stop the import, not the app
            cancellation.Cancel();
        }

        Console.WriteLine($"Importing {files.Count} file(s)... Press Ctrl+C to cancel.");
        Console.CancelKeyPress += CancelImport;
        try
        {
            return ImportAndPrintAlerts(importer, files, progress, cancellation.Token);
        }
        finally
        {
            Console.CancelKeyPress -= CancelImport; // at the menu, Ctrl+C closes the app as usual
        }
    }

    private IReadOnlyList<FileImportResult> ImportAndPrintAlerts(
        IStationFileImporter importer, IReadOnlyList<string> files, ImportProgress progress, CancellationToken cancellation)
    {
        using var display = new ImportDisplay(progress);
        var alertCount = 0;
        void PrintAlert(object? sender, AlertRaisedEventArgs e)
        {
            // Thousands of lines would hide the summary. All alerts are stored anyway. Interlocked,
            // because in a concurrent import several threads raise alerts at the same time.
            if (Interlocked.Increment(ref alertCount) <= MaxAlertsPrinted)
            {
                display.WriteLine($"ALERT {e.Alert.StationId} {e.Alert.Timestamp:u} {e.Alert.Reason}");
            }
        }

        publisher.AlertRaised += PrintAlert;
        try
        {
            return importer.Import(files, cancellation);
        }
        finally
        {
            publisher.AlertRaised -= PrintAlert; // or the next import would print everything twice
            if (alertCount > MaxAlertsPrinted)
            {
                display.WriteLine($"... and {alertCount - MaxAlertsPrinted:N0} more alerts.");
            }
        }
    }

    private void LogSummary(IReadOnlyList<FileImportResult> results)
    {
        foreach (var result in results)
        {
            var counts = $"{Path.GetFileName(result.FilePath)}: {result.LinesRead} lines read, {result.Accepted} accepted, "
                + $"{result.Rejected} rejected.";
            if (result.IsComplete)
            {
                logger.Info(counts);
            }
            else
            {
                logger.Error($"{counts} {result.Error}");
            }
        }
    }

    private static void PrintSummary(IReadOnlyList<FileImportResult> results)
    {
        foreach (var result in results)
        {
            Console.WriteLine();
            Console.WriteLine(Path.GetFileName(result.FilePath));
            Console.WriteLine(
                $"  {result.LinesRead:N0} lines read, {result.Accepted:N0} accepted, {result.Rejected:N0} rejected "
                + $"in {result.Duration.TotalSeconds:F2} s");
            foreach (var (kind, count) in result.RejectedByKind.Where(entry => entry.Value > 0))
            {
                Console.WriteLine($"    {kind}: {count:N0}");
            }
            if (!result.IsComplete)
            {
                Console.WriteLine($"  Stopped: {result.Error}");
            }
        }
        Console.WriteLine();
    }
}
