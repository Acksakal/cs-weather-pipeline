using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Tests.Models;

public class ReadingTests
{
    private static readonly DateTimeOffset Noon = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    // Valid defaults: each test changes only the value it is about.
    private static Reading Create(
        string stationId = "ST-1",
        DateTimeOffset? timestamp = null,
        double temperature = 20,
        double humidity = 50,
        double pressure = 1013,
        double wind = 5) =>
        new(stationId, timestamp ?? Noon, temperature, humidity, pressure, wind);

    [Fact]
    public void Constructor_ValidValues_KeepsEveryField()
    {
        var reading = new Reading("ST-1", Noon, -3.5, 81.2, 1009.4, 7.8);

        Assert.Equal("ST-1", reading.StationId);
        Assert.Equal(Noon, reading.Timestamp);
        Assert.Equal(-3.5, reading.TemperatureC);
        Assert.Equal(81.2, reading.HumidityPct);
        Assert.Equal(1009.4, reading.PressureHPa);
        Assert.Equal(7.8, reading.WindSpeedMs);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("1234567890123456")] // 16 characters
    public void Constructor_StationIdAtLengthLimit_IsAccepted(string id) =>
        Assert.Equal(id, Create(stationId: id).StationId);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345678901234567")] // 17 characters
    public void Constructor_InvalidStationId_Throws(string? id) =>
        // ThrowsAny also accepts subclasses: null gives ArgumentNullException.
        Assert.ThrowsAny<ArgumentException>(() => Create(stationId: id!));

    [Fact]
    public void Constructor_TimestampNotUtc_Throws()
    {
        var local = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.FromHours(2));

        Assert.Throws<ArgumentException>(() => Create(timestamp: local));
    }

    [Theory]
    [InlineData(-60)]
    [InlineData(60)]
    public void Constructor_TemperatureAtLimit_IsAccepted(double value) =>
        Assert.Equal(value, Create(temperature: value).TemperatureC);

    [Theory]
    [InlineData(-60.1)]
    [InlineData(60.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_InvalidTemperature_Throws(double value) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(temperature: value));

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Constructor_HumidityAtLimit_IsAccepted(double value) =>
        Assert.Equal(value, Create(humidity: value).HumidityPct);

    [Theory]
    [InlineData(-0.1)]
    [InlineData(100.1)]
    [InlineData(double.NaN)]
    public void Constructor_InvalidHumidity_Throws(double value) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(humidity: value));

    [Theory]
    [InlineData(870)]
    [InlineData(1085)]
    public void Constructor_PressureAtLimit_IsAccepted(double value) =>
        Assert.Equal(value, Create(pressure: value).PressureHPa);

    [Theory]
    [InlineData(869.9)]
    [InlineData(1085.1)]
    [InlineData(double.NaN)]
    public void Constructor_InvalidPressure_Throws(double value) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(pressure: value));

    [Theory]
    [InlineData(0)]
    [InlineData(120)]
    public void Constructor_WindAtLimit_IsAccepted(double value) =>
        Assert.Equal(value, Create(wind: value).WindSpeedMs);

    [Theory]
    [InlineData(-0.1)]
    [InlineData(120.1)]
    [InlineData(double.NaN)]
    public void Constructor_InvalidWind_Throws(double value) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(wind: value));

    [Fact]
    public void Properties_HaveNoSetters() =>
        Assert.All(typeof(Reading).GetProperties(), property => Assert.False(property.CanWrite));

    [Fact]
    public void Equals_SameValues_IsTrue() => Assert.Equal(Create(), Create());

    [Fact]
    public void Key_SameStationAndTime_IsEqualEvenIfValuesDiffer() =>
        Assert.Equal(Create(temperature: 1).Key, Create(temperature: 2).Key);

    [Fact]
    public void Key_DifferentStationOrTime_IsDifferent()
    {
        Assert.NotEqual(Create(stationId: "A").Key, Create(stationId: "B").Key);
        Assert.NotEqual(Create().Key, Create(timestamp: Noon.AddMinutes(1)).Key);
    }
}
