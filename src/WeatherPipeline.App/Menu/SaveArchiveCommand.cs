using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.App.Menu;

/// <summary>Saves every stored reading to a binary archive.</summary>
internal sealed class SaveArchiveCommand(IStore<ReadingKey, Reading> readings, IStore<string, Station> stations)
{
    public void Run()
    {
        if (readings.Count == 0)
        {
            // An empty archive would be valid, but could replace a good one by mistake.
            Console.WriteLine("There are no readings to save.");
            return;
        }

        var path = Prompt.FilePath("Archive file (replaced if it exists)", Defaults.ArchivePath);
        if (Path.GetDirectoryName(path) is { } directory)
        {
            Directory.CreateDirectory(directory);
        }
        // A concurrent import stores the stations mixed. Sorted, the same readings always give the
        // same file, and loading it checks the rules in time order.
        ReadingArchive.Save(path, readings.GetAll()
            .OrderBy(reading => reading.StationId, StringComparer.Ordinal)
            .ThenBy(reading => reading.Timestamp));

        Console.WriteLine(
            $"{readings.Count:N0} readings from {stations.Count} station(s) saved to {path} "
            + $"({new FileInfo(path).Length:N0} bytes)");
    }
}
