using System.Collections.Concurrent;
using WeatherPipeline.Core.Alerts;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Processing;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.Tests.Processing;

/// <summary>Stores and a publisher connected as in the app, for one import.</summary>
internal sealed class Pipeline
{
    // The default limits are low, so that even a small import raises alerts of every kind.
    public Pipeline(double temperatureLimit = 15, double windLimit = 5, int silenceMinutes = 2)
    {
        var silence = TimeSpan.FromMinutes(silenceMinutes);
        Publisher = new PipelinePublisher(
            silence, [AlertRules.TemperatureAbove(temperatureLimit), AlertRules.WindAbove(windLimit), AlertRules.SilentLongerThan(silence)]);
        Publisher.ReadingAccepted += (_, e) => Readings.TryAdd(e.Reading);
        Publisher.AlertRaised += (_, e) => Alerts.TryAdd(e.Alert);
        Publisher.LineRejected += (_, e) => Rejections.Enqueue(e.Rejection);
        FileImporter = new StationFileImporter(Publisher.Accept, Publisher.Reject, Progress);
    }

    public InMemoryStore<ReadingKey, Reading> Readings { get; } = new(reading => reading.Key);
    public InMemoryStore<AlertKey, Alert> Alerts { get; } = new(alert => alert.Key);
    public ConcurrentQueue<Core.Parsing.Rejection> Rejections { get; } = new();
    public ImportProgress Progress { get; } = new();
    public PipelinePublisher Publisher { get; }

    /// <summary>Imports one file at a time; also what the concurrent importers are made from.</summary>
    public StationFileImporter FileImporter { get; }
}
