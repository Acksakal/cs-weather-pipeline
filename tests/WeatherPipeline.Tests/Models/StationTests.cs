using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Tests.Models;

public class StationTests
{
    [Theory]
    [InlineData("A")]
    [InlineData("1234567890123456")] // 16 characters
    public void Constructor_ValidId_KeepsId(string id) => Assert.Equal(id, new Station(id).Id);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345678901234567")] // 17 characters
    public void Constructor_InvalidId_Throws(string? id) =>
        Assert.ThrowsAny<ArgumentException>(() => new Station(id!));

    [Fact]
    public void Properties_HaveNoSetters() =>
        Assert.All(typeof(Station).GetProperties(), property => Assert.False(property.CanWrite));
}
