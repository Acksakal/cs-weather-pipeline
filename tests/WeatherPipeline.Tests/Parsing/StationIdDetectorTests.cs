using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Tests.Parsing;

public class StationIdDetectorTests
{
    private static string Line(string id) => $"{id},2026-01-15T12:00:00Z,20,50,1013,5";

    [Fact]
    public void Detect_FirstLineIsTheOddOneOut_ReturnsMostCommon() =>
        Assert.Equal("A", StationIdDetector.Detect([Line("B"), Line("A"), Line("A")]));

    [Fact]
    public void Detect_Tie_ReturnsEarliest() =>
        Assert.Equal("B", StationIdDetector.Detect([Line("B"), Line("A")]));

    [Fact]
    public void Detect_IgnoresUnusableLines() =>
        Assert.Equal("A", StationIdDetector.Detect(["", "junk", "junk", Line(" "), Line(" "), Line("A")]));

    [Fact]
    public void Detect_NothingUsable_ReturnsNull()
    {
        Assert.Null(StationIdDetector.Detect([]));
        Assert.Null(StationIdDetector.Detect(["", "junk"]));
    }
}
