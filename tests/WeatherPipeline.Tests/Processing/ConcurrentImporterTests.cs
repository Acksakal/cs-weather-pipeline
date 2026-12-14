using System.Collections.Concurrent;
using WeatherPipeline.Core.Generation;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;
using WeatherPipeline.Core.Processing;
using WeatherPipeline.Core.Reports;

namespace WeatherPipeline.Tests.Processing;

/// <summary>The tests that every concurrent importer must pass (FR-C2). Each subclass runs them all.</summary>
public abstract class ConcurrentImporterTests : IDisposable
{
    // Only reached if a test is about to fail, so it does not slow down a passing run.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    protected abstract IStationFileImporter CreateImporter(StationFileImporter fileImporter);

    private IReadOnlyList<string> Generate(int stations, int lines, double brokenShare = 0.1) =>
        SampleDataGenerator.Generate(_directory.PathOf("data"), new GeneratorSettings(stations, lines, brokenShare, seed: 1));

    private string WriteValidFile(string id) =>
        _directory.WriteLines(id + ".csv", StationFileFormat.Header, $"{id},2026-01-15T12:00:00Z,20,50,1013,5");

    [Fact]
    public void Import_FiveFiles_AreInProgressAtTheSameTime() // FR-C1
    {
        var paths = Enumerable.Range(1, 5).Select(i => WriteValidFile($"S{i}")).ToList();
        using var allFive = new Barrier(5);
        var met = 0;
        var importer = CreateImporter(new StationFileImporter(
            _ =>
            {
                // Passes only when all five files have delivered a reading and none has finished.
                if (allFive.SignalAndWait(Timeout))
                {
                    Interlocked.Increment(ref met);
                }
            },
            _ => { }));

        importer.Import(paths);

        Assert.Equal(5, met);
    }

    [Fact]
    public void Import_GivesTheSameAsOneFileAtATime() // FR-C4
    {
        var paths = Generate(5, 5_000);
        var expected = new Pipeline();
        var actual = new Pipeline();

        var expectedResults = expected.FileImporter.Import(paths);
        var actualResults = CreateImporter(actual.FileImporter).Import(paths);

        var readings = expected.Readings.GetAll();
        var concurrentReadings = actual.Readings.GetAll();
        Assert.Equal(22_500, readings.Count);
        Assert.Equal(readings.ToHashSet(), concurrentReadings.ToHashSet());
        Assert.NotEmpty(expected.Alerts.GetAll());
        Assert.Equal(expected.Alerts.GetAll().ToHashSet(), actual.Alerts.GetAll().ToHashSet());
        Assert.Equal(expected.Rejections.ToHashSet(), actual.Rejections.ToHashSet());

        Assert.Equal(paths, actualResults.Select(result => result.FilePath));
        Assert.Equal(expectedResults.Select(result => result.Accepted), actualResults.Select(result => result.Accepted));

        Assert.Equal(StationTemperatureReport.Create(readings), StationTemperatureReport.Create(concurrentReadings));
        Assert.Equal(DailyTemperatureReport.Create(readings), DailyTemperatureReport.Create(concurrentReadings));
        Assert.Equal(WindiestReadingsReport.Create(readings, 50), WindiestReadingsReport.Create(concurrentReadings, 50));
        Assert.Equal(HourlyReadingsReport.Create(readings), HourlyReadingsReport.Create(concurrentReadings));
        Assert.Equal(RejectedLinesReport.Create(expectedResults), RejectedLinesReport.Create(actualResults));
        Assert.Equal(
            TopRuleBreakersReport.Create(expected.Alerts.GetAll()), TopRuleBreakersReport.Create(actual.Alerts.GetAll()));
    }

    [Fact]
    public void Import_TwentyRuns_CountsAreExactEveryTime() // FR-C3
    {
        var paths = Generate(5, 2_000);
        for (var run = 0; run < 20; run++)
        {
            var pipeline = new Pipeline();

            var results = CreateImporter(pipeline.FileImporter).Import(paths);

            Assert.Equal(10_000, pipeline.Progress.Lines);
            Assert.Equal(10_000, results.Sum(result => result.LinesRead));
            Assert.Equal(9_000, pipeline.Readings.Count);
            Assert.Equal(1_000, pipeline.Rejections.Count);
        }
    }

    [Fact]
    public void Import_Cancelled_EveryFileStopsWithinOneLine() // FR-C5
    {
        var paths = Generate(5, 20_000, brokenShare: 0);
        using var cancellation = new CancellationTokenSource();
        var pipeline = new Pipeline();
        var cancelled = false;
        var count = 0;
        var late = 0;
        pipeline.Publisher.ReadingAccepted += (_, _) =>
        {
            if (Volatile.Read(ref cancelled))
            {
                Interlocked.Increment(ref late);
            }
            if (Interlocked.Increment(ref count) == 1_000)
            {
                cancellation.Cancel();
                Volatile.Write(ref cancelled, true);
            }
        };

        var results = CreateImporter(pipeline.FileImporter).Import(paths, cancellation.Token);

        // The other four may each have been in the middle of one line.
        Assert.InRange(late, 0, 4);
        // The summary says what finished, and it matches what was stored: nothing is half-done.
        Assert.Equal(paths, results.Select(result => result.FilePath));
        Assert.All(results, result => Assert.Contains("cancelled", result.Error));
        Assert.Equal(pipeline.Readings.Count, results.Sum(result => result.Accepted));
        Assert.Equal(pipeline.Progress.Lines, results.Sum(result => result.LinesRead));
    }

    [Fact]
    public void Import_CancelledBeforeItStarts_ReadsNothing()
    {
        var pipeline = new Pipeline();

        var results = CreateImporter(pipeline.FileImporter)
            .Import([WriteValidFile("A"), WriteValidFile("B")], new CancellationToken(canceled: true));

        Assert.Equal(2, results.Count);
        Assert.All(results, result => Assert.False(result.IsComplete));
        Assert.Equal(0, pipeline.Progress.Lines);
    }

    [Fact]
    public void Import_UnusableFiles_DoNotStopOtherFiles()
    {
        var pipeline = new Pipeline();
        string[] paths =
        [
            WriteValidFile("A"),
            _directory.PathOf("missing.csv"),
            _directory.WriteLines("wrong.csv", "something else"),
            WriteValidFile("B"),
        ];

        var results = CreateImporter(pipeline.FileImporter).Import(paths);

        Assert.Equal(paths, results.Select(result => result.FilePath));
        Assert.Equal([true, false, false, true], results.Select(result => result.IsComplete));
        Assert.Equal(2, pipeline.Readings.Count);
    }

    [Fact]
    public void Import_HandlerThrows_ReachesTheCallerAndStopsTheOtherFiles()
    {
        var paths = Generate(2, 20_000, brokenShare: 0);
        var first = 0;
        var importer = CreateImporter(new StationFileImporter(
            _ =>
            {
                if (Interlocked.Exchange(ref first, 1) == 0)
                {
                    throw new InvalidOperationException("A bug.");
                }
            },
            _ => { }));

        var exception = Assert.Throws<InvalidOperationException>(() => importer.Import(paths));

        Assert.Equal("A bug.", exception.Message);
    }

    [Fact]
    public void Import_MoreFilesThanThreads_ImportsThemAll()
    {
        var paths = Enumerable.Range(1, 100).Select(i => WriteValidFile($"S{i}")).ToList();
        var stations = new ConcurrentBag<string>();

        var results = CreateImporter(new StationFileImporter(reading => stations.Add(reading.StationId), _ => { })).Import(paths);

        Assert.Equal(100, results.Count(result => result.IsComplete));
        Assert.Equal(100, stations.Distinct().Count());
    }

    [Fact]
    public void Import_NoFiles_ReturnsNothing() => Assert.Empty(CreateImporter(new Pipeline().FileImporter).Import([]));

    [Fact]
    public void Import_BlankPath_ThrowsBeforeImportingAnything()
    {
        var pipeline = new Pipeline();

        Assert.Throws<ArgumentException>(() => CreateImporter(pipeline.FileImporter).Import([WriteValidFile("A"), " "]));

        Assert.Equal(0, pipeline.Progress.Lines);
    }

    [Fact]
    public void Constructor_Null_Throws() => Assert.Throws<ArgumentNullException>(() => CreateImporter(null!));
}
