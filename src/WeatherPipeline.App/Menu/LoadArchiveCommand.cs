using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.App.Menu;

/// <summary>Adds the readings of an archive to those already stored.</summary>
internal sealed class LoadArchiveCommand(PipelinePublisher publisher, IStore<ReadingKey, Reading> readings)
{
    public void Run()
    {
        var path = Prompt.FilePath("Archive file", Defaults.ArchivePath);
        var countBefore = readings.Count;
        var loaded = ReadingArchive.Load(path);

        // The archive holds no alerts. Sending the readings through the publisher, like an
        // import, stores them and checks the rules again.
        foreach (var reading in loaded)
        {
            publisher.Accept(reading);
        }

        Console.WriteLine($"{loaded.Count:N0} readings loaded, {readings.Count - countBefore:N0} of them new.");
    }
}
