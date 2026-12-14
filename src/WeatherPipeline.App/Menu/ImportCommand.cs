using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.App.Menu;

/// <summary>Imports one file, or every station file in a folder, and prints a summary.</summary>
internal sealed class ImportCommand(
    PipelinePublisher publisher,
    IStore<ReadingKey, Reading> readings,
    List<FileImportResult> importResults)
{
    private const string StationFilePattern = "*.csv";
    private const int MaxAlertsPrinted = 10;

    public void Run()
    {
        var path = Prompt.FilePath("File or folder", Defaults.DataDirectory);
        var files = FindFiles(path);
        var countBefore = readings.Count;

        var results = ImportAndPrintAlerts(files);

        importResults.AddRange(results);
        PrintSummary(results);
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

    private IReadOnlyList<FileImportResult> ImportAndPrintAlerts(IReadOnlyList<string> files)
    {
        var alertCount = 0;
        void PrintAlert(object? sender, AlertRaisedEventArgs e)
        {
            // Thousands of lines would hide the summary. All alerts are stored anyway.
            if (++alertCount <= MaxAlertsPrinted)
            {
                Console.WriteLine($"ALERT {e.Alert.StationId} {e.Alert.Timestamp:u} {e.Alert.Reason}");
            }
        }

        Console.WriteLine($"Importing {files.Count} file(s)...");
        publisher.AlertRaised += PrintAlert;
        try
        {
            return new StationFileImporter(publisher.Accept, publisher.Reject).Import(files);
        }
        finally
        {
            publisher.AlertRaised -= PrintAlert; // or the next import would print everything twice
            if (alertCount > MaxAlertsPrinted)
            {
                Console.WriteLine($"... and {alertCount - MaxAlertsPrinted:N0} more alerts.");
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
