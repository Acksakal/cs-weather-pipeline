using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Tests.Models;

public class AlertTests
{
    private static readonly DateTimeOffset Noon = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_ValidValues_KeepsEveryField()
    {
        var alert = new Alert("ST-1", Noon, "HighWind", "Wind was 31 m/s");

        Assert.Equal("ST-1", alert.StationId);
        Assert.Equal(Noon, alert.Timestamp);
        Assert.Equal("HighWind", alert.RuleName);
        Assert.Equal("Wind was 31 m/s", alert.Reason);
    }

    [Theory]
    [InlineData(null, "HighWind", "reason")]
    [InlineData(" ", "HighWind", "reason")]
    [InlineData("12345678901234567", "HighWind", "reason")]
    [InlineData("ST-1", null, "reason")]
    [InlineData("ST-1", " ", "reason")]
    [InlineData("ST-1", "HighWind", null)]
    [InlineData("ST-1", "HighWind", " ")]
    public void Constructor_InvalidText_Throws(string? stationId, string? ruleName, string? reason) =>
        Assert.ThrowsAny<ArgumentException>(() => new Alert(stationId!, Noon, ruleName!, reason!));

    [Fact]
    public void Constructor_TimestampNotUtc_Throws()
    {
        var local = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.FromHours(2));

        Assert.Throws<ArgumentException>(() => new Alert("ST-1", local, "HighWind", "reason"));
    }

    [Fact]
    public void Properties_HaveNoSetters() =>
        Assert.All(typeof(Alert).GetProperties(), property => Assert.False(property.CanWrite));

    [Fact]
    public void Key_DifferentRule_IsDifferent() =>
        Assert.NotEqual(
            new Alert("ST-1", Noon, "HighWind", "reason").Key,
            new Alert("ST-1", Noon, "HighTemperature", "reason").Key);
}
