using WeatherPipeline.Core.Generation;

namespace WeatherPipeline.Tests.Generation;

public class GeneratorSettingsTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, 100, 0.1)]
    [InlineData(1, 0, 0.1)]
    [InlineData(1, 100, -0.1)]
    [InlineData(1, 100, 1.1)]
    [InlineData(1, 100, double.NaN)]
    [InlineData(1, 100, 0.05)] // 5 broken lines cannot cover 6 kinds
    public void Constructor_InvalidValues_Throws(int stations, int lines, double share) =>
        Assert.ThrowsAny<ArgumentException>(() => new GeneratorSettings(stations, lines, share, seed: 1));

    [Theory]
    [InlineData(100, 0, 0)]
    [InlineData(100, 0.06, 6)]
    [InlineData(100, 1, 100)]
    public void Constructor_ValidShare_GivesNumberOfBrokenLines(int lines, double share, int expected) =>
        Assert.Equal(expected, new GeneratorSettings(1, lines, share, seed: 1).BrokenLinesPerStation);

    [Fact]
    public void Constructor_StartNotUtc_Throws() =>
        Assert.Throws<ArgumentException>(
            () => new GeneratorSettings(1, 100, 0, 1, start: Start.ToOffset(TimeSpan.FromHours(2))));

    [Fact]
    public void Constructor_IntervalTooShort_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new GeneratorSettings(1, 100, 0, 1, interval: TimeSpan.FromMilliseconds(1)));

    [Fact]
    public void Constructor_LastLineBeyondLatestDate_Throws() =>
        Assert.Throws<ArgumentException>(
            () => new GeneratorSettings(1, 100, 0, 1, interval: TimeSpan.FromDays(100_000)));
}
