using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Reports;

namespace WeatherPipeline.Tests.Reports;

public sealed class StationTemperatureReportTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static Reading At(string stationId, int minute, double temperature) =>
        new(stationId, Start.AddMinutes(minute), temperature, 50, 1013, 5);

    [Fact]
    public void Create_KnownData_GivesAverageMinimumAndMaximumPerStation() // FR-R1
    {
        Reading[] readings =
        [
            At("ST-02", 0, -4),
            At("ST-01", 0, 10),
            At("ST-01", 1, 25),
            At("ST-02", 1, -8),
            At("ST-01", 2, 13),
        ];

        Assert.Equal(
            [new StationTemperature("ST-01", 16, 10, 25), new StationTemperature("ST-02", -6, -8, -4)],
            StationTemperatureReport.Create(readings));
    }

    [Fact]
    public void Create_OneReading_IsAverageMinimumAndMaximum() =>
        Assert.Equal(
            [new StationTemperature("ST-01", 7.5, 7.5, 7.5)],
            StationTemperatureReport.Create([At("ST-01", 0, 7.5)]));

    [Fact]
    public void Create_OtherOrder_GivesExactlyTheSameAverage()
    {
        // (0.1 + 0.2) + 0.3 and (0.3 + 0.2) + 0.1 differ in the last digit.
        Reading[] readings = [At("ST-01", 0, 0.1), At("ST-01", 1, 0.2), At("ST-01", 2, 0.3)];

        Assert.Equal(
            StationTemperatureReport.Create(readings),
            StationTemperatureReport.Create(readings.Reverse()));
    }

    [Fact]
    public void Create_IdsDifferOnlyInCase_AreDifferentStations() =>
        Assert.Equal(
            ["A", "a"],
            StationTemperatureReport.Create([At("a", 0, 1), At("A", 0, 2)]).Select(row => row.StationId));

    [Fact]
    public void Create_NoReadings_IsEmpty() => Assert.Empty(StationTemperatureReport.Create([])); // FR-R7

    [Fact]
    public void Create_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => StationTemperatureReport.Create(null!));
}
