using System.Globalization;
using WeatherPipeline.Core.Generation;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Tests.Generation;

public sealed class SampleDataGeneratorTests : IDisposable
{
    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private IReadOnlyList<string> Generate(string folder, GeneratorSettings settings) =>
        SampleDataGenerator.Generate(_directory.PathOf(folder), settings);

    [Fact]
    public void Generate_FiveStationsOf100000Lines_WritesThemAll() // FR-G1
    {
        var paths = Generate("a", new GeneratorSettings(5, 100_000, 0.1, seed: 1));

        Assert.Equal(5, paths.Distinct().Count());
        Assert.All(paths, path => Assert.Equal(100_001, File.ReadLines(path).Count())); // plus the header
    }

    [Fact]
    public void Generate_EveryFileHasEveryKindInEqualNumbers() // FR-G2
    {
        var paths = Generate("a", new GeneratorSettings(2, 6_000, 0.1, seed: 1));

        foreach (var path in paths)
        {
            var kinds = StationFileReader.Read(path)
                .Where(result => !result.IsAccepted)
                .CountBy(result => result.Rejection!.Kind)
                .OrderBy(pair => pair.Key);

            Assert.Equal(
                Enum.GetValues<ProblemKind>().Select(kind => KeyValuePair.Create(kind, 100)),
                kinds);
        }
    }

    [Fact]
    public void Generate_ZeroShare_HasNoBrokenLines()
    {
        var path = Generate("a", new GeneratorSettings(1, 500, 0, seed: 1))[0];

        Assert.All(StationFileReader.Read(path), result => Assert.True(result.IsAccepted));
    }

    [Fact]
    public void Generate_FullShare_HasOnlyBrokenLines()
    {
        var path = Generate("a", new GeneratorSettings(1, 600, 1, seed: 1))[0];

        var results = StationFileReader.Read(path).ToList();

        Assert.Equal(600, results.Count);
        Assert.All(results, result => Assert.False(result.IsAccepted));
    }

    [Fact]
    public void Generate_SameSettings_GivesIdenticalBytes() // FR-G3
    {
        var settings = new GeneratorSettings(3, 1_000, 0.1, seed: 42);

        var first = Generate("a", settings);
        var second = Generate("b", settings);

        Assert.Equal(first.Select(File.ReadAllBytes), second.Select(File.ReadAllBytes));
    }

    [Fact]
    public void Generate_OtherCulture_GivesIdenticalBytes()
    {
        var settings = new GeneratorSettings(1, 1_000, 0.1, seed: 42);
        var first = Generate("a", settings)[0];
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            var second = Generate("b", settings)[0];

            Assert.Equal(File.ReadAllBytes(first), File.ReadAllBytes(second));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Generate_OtherSeed_GivesOtherContent()
    {
        var first = Generate("a", new GeneratorSettings(1, 100, 0, seed: 1))[0];
        var second = Generate("b", new GeneratorSettings(1, 100, 0, seed: 2))[0];

        Assert.NotEqual(File.ReadAllBytes(first), File.ReadAllBytes(second));
    }

    [Fact]
    public void Generate_SmallerSecondRun_ReplacesFileCompletely()
    {
        Generate("a", new GeneratorSettings(1, 1_000, 0, seed: 1));

        var path = Generate("a", new GeneratorSettings(1, 10, 0, seed: 1))[0];

        Assert.Equal(11, File.ReadLines(path).Count());
    }

    [Fact]
    public void Generate_ValuesChangeGraduallyAndTimeAdvances() // FR-G4
    {
        var path = Generate("a", new GeneratorSettings(1, 20_000, 0, seed: 1))[0];
        var readings = StationFileReader.Read(path).Select(result => result.Reading!).ToList();

        // Each limit is the largest step the simulator can make, plus 0.1 for rounding.
        foreach (var (previous, next) in readings.Zip(readings.Skip(1)))
        {
            Assert.Equal(TimeSpan.FromMinutes(1), next.Timestamp - previous.Timestamp);
            Assert.InRange(Math.Abs(next.TemperatureC - previous.TemperatureC), 0, 0.3);
            Assert.InRange(Math.Abs(next.HumidityPct - previous.HumidityPct), 0, 0.7);
            Assert.InRange(Math.Abs(next.PressureHPa - previous.PressureHPa), 0, 0.5);
            Assert.InRange(Math.Abs(next.WindSpeedMs - previous.WindSpeedMs), 0, 0.5);
        }

        // Gradual must not mean constant.
        Assert.True(readings.Max(r => r.TemperatureC) - readings.Min(r => r.TemperatureC) > 5);
    }
}
