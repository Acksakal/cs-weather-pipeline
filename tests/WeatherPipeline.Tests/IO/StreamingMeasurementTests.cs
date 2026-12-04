using System.Diagnostics;
using WeatherPipeline.Core.Generation;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Storage;
using Xunit.Abstractions;

namespace WeatherPipeline.Tests.IO;

/// <summary>
/// The measured numbers in the README come from these tests. To see them, run:
/// <c>dotnet test --filter "FullyQualifiedName~StreamingMeasurementTests" --logger "console;verbosity=detailed"</c>
/// </summary>
[Collection(MeasurementCollection.Name)]
public sealed class StreamingMeasurementTests(ITestOutputHelper output) : IDisposable
{
    // Live memory is measured every this many lines, after a full garbage collection.
    private const int SampleEvery = 50_000;

    // Far below what keeping the lines would cost (the large file is about 48 MB).
    private const long ToleranceBytes = 1024 * 1024;

    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Fact]
    public void Import_TenTimesLargerFile_UsesAboutTheSameMemory() // FR-I1
    {
        var small = Generate("small", 100_000);
        var large = Generate("large", 1_000_000);

        var smallPeak = PeakLiveMemoryDuringImport(small);
        var largePeak = PeakLiveMemoryDuringImport(large);

        output.WriteLine($"File sizes: {Megabytes(new FileInfo(small).Length)} and {Megabytes(new FileInfo(large).Length)}");
        output.WriteLine($"Peak extra live memory, 100,000 lines:   {Kilobytes(smallPeak)}");
        output.WriteLine($"Peak extra live memory, 1,000,000 lines: {Kilobytes(largePeak)}");
        Assert.InRange(largePeak - smallPeak, -ToleranceBytes, ToleranceBytes);
    }

    [Fact]
    public void Archive_IsSmallerThanTheTextFiles() // FR-A2
    {
        var paths = SampleDataGenerator.Generate(
            _directory.PathOf("data"), new GeneratorSettings(5, 100_000, 0.1, seed: 42));
        var store = new InMemoryStore<ReadingKey, Reading>(reading => reading.Key);
        var started = Stopwatch.GetTimestamp();
        new StationFileImporter(reading => store.TryAdd(reading), _ => { }).Import(paths);
        var importTime = Stopwatch.GetElapsedTime(started);
        var archive = _directory.PathOf("readings.bin");

        ReadingArchive.Save(archive, store.GetAll());

        var textBytes = paths.Sum(path => new FileInfo(path).Length);
        var archiveBytes = new FileInfo(archive).Length;
        output.WriteLine($"Sequential import of 5 × 100,000 lines: {importTime.TotalSeconds:F2} s, {store.Count:N0} readings stored");
        output.WriteLine($"Text files: {textBytes:N0} bytes; archive: {archiveBytes:N0} bytes ({100.0 * archiveBytes / textBytes:F0}%)");
        Assert.True(archiveBytes < textBytes);
    }

    private string Generate(string folder, int lines) =>
        SampleDataGenerator.Generate(_directory.PathOf(folder), new GeneratorSettings(1, lines, 0.1, seed: 1))[0];

    /// <summary>How much more live memory there is during the import than before it, at most.</summary>
    private static long PeakLiveMemoryDuringImport(string path)
    {
        var before = GC.GetTotalMemory(forceFullCollection: true);
        long peak = 0;
        long lines = 0;
        void Sample()
        {
            if (++lines % SampleEvery == 0)
            {
                peak = Math.Max(peak, GC.GetTotalMemory(forceFullCollection: true) - before);
            }
        }

        var result = Assert.Single(new StationFileImporter(_ => Sample(), _ => Sample()).Import([path]));

        Assert.True(result.IsComplete);
        return peak;
    }

    private static string Kilobytes(long bytes) => $"{bytes / 1024.0:N0} KB";

    private static string Megabytes(long bytes) => $"{bytes / (1024.0 * 1024):N1} MB";
}
