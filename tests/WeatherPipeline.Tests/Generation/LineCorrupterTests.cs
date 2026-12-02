using WeatherPipeline.Core.Generation;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Tests.Generation;

public class LineCorrupterTests
{
    [Theory]
    [InlineData(ProblemKind.WrongFieldCount)]
    [InlineData(ProblemKind.EmptyField)]
    [InlineData(ProblemKind.InvalidFormat)]
    [InlineData(ProblemKind.OutOfRange)]
    [InlineData(ProblemKind.EmptyLine)]
    [InlineData(ProblemKind.StationMismatch)]
    public void Corrupt_ParserRecognisesTheSameKind(ProblemKind kind)
    {
        const string Line = "ST-1,2026-01-15T12:00:00Z,20.0,50.0,1013.0,5.0";
        var random = new Random(1);

        // Many times, to reach every field and variant.
        for (var i = 0; i < 200; i++)
        {
            var result = LineParser.Parse(LineCorrupter.Corrupt(Line, kind, random), 2, "ST-1");

            Assert.Equal(kind, result.Rejection?.Kind);
        }
    }

    [Fact]
    public void Corrupt_UnknownKind_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => LineCorrupter.Corrupt("a", (ProblemKind)99, new Random(1)));
}
