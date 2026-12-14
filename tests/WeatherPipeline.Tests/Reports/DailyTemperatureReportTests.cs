using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Reports;

namespace WeatherPipeline.Tests.Reports;

public sealed class DailyTemperatureReportTests
{
    private static readonly DateOnly Day1 = new(2026, 1, 15);
    private static readonly DateOnly Day2 = new(2026, 1, 16);

    private static Reading At(string stationId, DateOnly day, TimeOnly time, double temperature) =>
        new(stationId, new DateTimeOffset(day, time, TimeSpan.Zero), temperature, 50, 1013, 5);

    [Fact]
    public void Create_KnownData_GivesExtremesPerStationPerDay() // FR-R2
    {
        Reading[] readings =
        [
            At("ST-02", Day1, new(12, 0), 3),
            At("ST-01", Day2, new(6, 0), -2),
            At("ST-01", Day2, new(14, 0), 9),
            At("ST-01", Day1, new(6, 0), 1),
            At("ST-01", Day1, new(14, 0), 12),
            At("ST-01", Day1, new(20, 0), 5),
        ];

        Assert.Equal(
            [
                new DailyTemperature("ST-01", Day1, HighestC: 12, LowestC: 1),
                new DailyTemperature("ST-01", Day2, HighestC: 9, LowestC: -2),
                new DailyTemperature("ST-02", Day1, HighestC: 3, LowestC: 3),
            ],
            DailyTemperatureReport.Create(readings));
    }

    [Fact]
    public void Create_DayChangesAtMidnightUtc()
    {
        Reading[] readings = [At("ST-01", Day1, new(23, 59, 59), 4), At("ST-01", Day2, new(0, 0), 3)];

        Assert.Equal(
            [new DailyTemperature("ST-01", Day1, 4, 4), new DailyTemperature("ST-01", Day2, 3, 3)],
            DailyTemperatureReport.Create(readings));
    }

    [Fact]
    public void Create_NoReadings_IsEmpty() => Assert.Empty(DailyTemperatureReport.Create([])); // FR-R7

    [Fact]
    public void Create_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => DailyTemperatureReport.Create(null!));
}
