using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Reports;

namespace WeatherPipeline.Tests.Reports;

public sealed class WindiestReadingsReportTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static readonly Reading Calm = At("ST-01", 0, 2);
    private static readonly Reading Breeze = At("ST-02", 0, 8);
    private static readonly Reading Gale = At("ST-01", 1, 20);
    private static readonly Reading Storm = At("ST-03", 0, 31);

    private static Reading At(string stationId, int minute, double wind) =>
        new(stationId, Start.AddMinutes(minute), 20, 50, 1013, wind);

    [Fact]
    public void Create_KnownData_GivesTopNAcrossStations() => // FR-R3
        Assert.Equal([Storm, Gale], WindiestReadingsReport.Create([Calm, Gale, Breeze, Storm], 2));

    [Theory]
    [InlineData(4)]
    [InlineData(100)]
    [InlineData(int.MaxValue)]
    public void Create_CountNotBelowTheData_GivesEverything(int count) => // FR-R3
        Assert.Equal([Storm, Gale, Breeze, Calm], WindiestReadingsReport.Create([Calm, Gale, Breeze, Storm], count));

    [Fact]
    public void Create_EqualWinds_AreOrderedByTimeThenStation()
    {
        var later = At("ST-01", 5, 10);
        var earlierB = At("ST-B", 0, 10);
        var earlierA = At("ST-A", 0, 10);

        Assert.Equal([earlierA, earlierB], WindiestReadingsReport.Create([later, earlierB, earlierA], 2));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_CountBelowOne_Throws(int count) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => WindiestReadingsReport.Create([Calm], count));

    [Fact]
    public void Create_NoReadings_IsEmpty() => Assert.Empty(WindiestReadingsReport.Create([], 10)); // FR-R7

    [Fact]
    public void Create_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => WindiestReadingsReport.Create(null!, 10));
}
