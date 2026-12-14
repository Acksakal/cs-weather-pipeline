using System.Diagnostics;
using System.Runtime;
using WeatherPipeline.Core.Generation;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Processing;
using Xunit.Abstractions;

namespace WeatherPipeline.Tests.Processing;

/// <summary>
/// The timings in the README (FR-C6) come from this test. To see them, run:
/// <c>dotnet test -c Release --filter "FullyQualifiedName~ImportTimingTests" --logger "console;verbosity=detailed"</c>
/// </summary>
/// <remarks>
/// It does not check which version is faster: that depends on the machine and on what else is
/// running, and a test must not depend on luck (NFR-6).
/// </remarks>
[Collection(MeasurementCollection.Name)]
public sealed class ImportTimingTests(ITestOutputHelper output) : IDisposable
{
    private const int Runs = 5;

    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Fact]
    public void Import_FiveFilesOf100000Lines_AllVersions() // FR-C6, NFR-7
    {
        var paths = SampleDataGenerator.Generate(_directory.PathOf("data"), new GeneratorSettings(5, 100_000, 0.1, seed: 42));
        var versions = new (string Name, Func<StationFileImporter, IStationFileImporter> Create)[]
        {
            ("One file at a time", files => files),
            ("Dedicated threads", files => new ThreadImporter(files)),
            ("Thread pool", files => new PoolImporter(files)),
        };
        var parseOnly = versions.ToDictionary(version => version.Name, _ => new List<double>());
        var full = versions.ToDictionary(version => version.Name, _ => new List<double>());

        // The versions take turns, so that a slow moment of the machine does not hit only one.
        // Run 0 is not recorded: it includes the JIT compilation.
        for (var run = 0; run <= Runs; run++)
        {
            foreach (var (name, create) in versions)
            {
                var parseTime = Measure(create(new StationFileImporter(_ => { }, _ => { })), paths);
                var pipeline = new Pipeline(temperatureLimit: 25, windLimit: 15, silenceMinutes: 10); // as in the app
                var fullTime = Measure(create(pipeline.FileImporter), paths);
                Assert.Equal(450_000, pipeline.Readings.Count);
                if (run > 0)
                {
                    parseOnly[name].Add(parseTime);
                    full[name].Add(fullTime);
                }
            }
        }

        output.WriteLine($"{Environment.ProcessorCount} logical processors, server GC: {GCSettings.IsServerGC}, median of {Runs} runs (fastest to slowest)");
        foreach (var (name, _) in versions)
        {
            output.WriteLine($"{name,-20} full import {Describe(full[name])}; reading and parsing only {Describe(parseOnly[name])}");
        }
        Assert.True(full["One file at a time"].Max() < 10_000, "NFR-7: the limit is 10 seconds.");
    }

    [Fact]
    public void Cancel_StopsWithinOneSecond() // FR-C5
    {
        var paths = SampleDataGenerator.Generate(_directory.PathOf("data"), new GeneratorSettings(5, 100_000, 0.1, seed: 42));
        foreach (var create in new Func<StationFileImporter, IStationFileImporter>[] { f => new ThreadImporter(f), f => new PoolImporter(f) })
        {
            using var cancellation = new CancellationTokenSource();
            long cancelledAt = 0;
            var count = 0;
            var importer = create(new StationFileImporter(
                _ =>
                {
                    if (Interlocked.Increment(ref count) == 10_000)
                    {
                        Volatile.Write(ref cancelledAt, Stopwatch.GetTimestamp());
                        cancellation.Cancel();
                    }
                },
                _ => { }));

            var results = importer.Import(paths, cancellation.Token);

            var elapsed = Stopwatch.GetElapsedTime(cancelledAt);
            output.WriteLine($"{importer.GetType().Name} stopped {elapsed.TotalMilliseconds:F1} ms after cancelling");
            Assert.All(results, result => Assert.False(result.IsComplete));
            Assert.True(elapsed < TimeSpan.FromSeconds(1));
        }
    }

    private static double Measure(IStationFileImporter importer, IReadOnlyList<string> paths)
    {
        GC.Collect(); // so that one run does not pay for the memory of the one before
        var started = Stopwatch.GetTimestamp();
        importer.Import(paths);
        return Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    }

    private static string Describe(List<double> times)
    {
        var sorted = times.Order().ToList();
        return $"{sorted[sorted.Count / 2]:F0} ms ({sorted[0]:F0} to {sorted[^1]:F0})";
    }
}
