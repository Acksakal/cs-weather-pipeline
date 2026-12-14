using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Reports;

namespace WeatherPipeline.Tests.Reports;

public sealed class HourlyReadingsReportTests
{
    private static Reading At(string stationId, int day, int hour, int minute) =>
        new(stationId, new DateTimeOffset(2026, 1, day, hour, minute, 0, TimeSpan.Zero), 20, 50, 1013, 5);

    [Fact]
    public void Create_KnownData_CountsPerStationPerHourOverAllDays() // FR-R6
    {
        Reading[] readings =
        [
            At("ST-02", 15, 23, 59),
            At("ST-01", 15, 0, 0),
            At("ST-01", 15, 9, 0),
            At("ST-01", 15, 9, 59),
            At("ST-01", 16, 9, 30), // another day, the same hour
        ];

        var rows = HourlyReadingsReport.Create(readings);

        Assert.Equal(
            [
                new HourlyReadingCount("ST-01", 0, 1),
                new HourlyReadingCount("ST-01", 9, 3),
                new HourlyReadingCount("ST-02", 23, 1),
            ],
            rows.Where(row => row.Count > 0));
    }

    [Fact]
    public void Create_ListsAll24HoursInOrder_WithZeros()
    {
        var rows = HourlyReadingsReport.Create([At("ST-01", 15, 9, 0)]);

        Assert.Equal(Enumerable.Range(0, 24), rows.Select(row => row.Hour));
        Assert.Equal(23, rows.Count(row => row.Count == 0));
    }

    [Fact]
    public void Create_NoReadings_IsEmpty() => Assert.Empty(HourlyReadingsReport.Create([])); // FR-R7

    [Fact]
    public void Create_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => HourlyReadingsReport.Create(null!));
}
