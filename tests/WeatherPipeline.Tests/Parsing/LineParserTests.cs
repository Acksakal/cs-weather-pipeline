using System.Globalization;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Tests.Parsing;

public class LineParserTests
{
    private const string ValidLine = "ST-1,2026-01-15T12:00:00Z,-3.5,81.2,1009.4,7.8";

    private static ParseResult Parse(string line) => LineParser.Parse(line, 7, "ST-1");

    private static void AssertRejected(string line, ProblemKind kind)
    {
        var result = Parse(line);

        Assert.False(result.IsAccepted);
        Assert.Null(result.Reading);
        Assert.Equal(7, result.Rejection.LineNumber);
        Assert.Equal(kind, result.Rejection.Kind);
        Assert.Equal(line, result.Rejection.RawText);
        Assert.NotEmpty(result.Rejection.Detail);
    }

    [Fact]
    public void Parse_ValidLine_GivesReading()
    {
        var result = Parse(ValidLine);

        Assert.True(result.IsAccepted);
        Assert.Null(result.Rejection);
        var noon = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(new Reading("ST-1", noon, -3.5, 81.2, 1009.4, 7.8), result.Reading);
    }

    [Theory]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,1013")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,1013,5,extra")]
    [InlineData("ST-1")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,12,5,50,1013,5")] // 12,5 looks like two fields
    public void Parse_WrongNumberOfFields_IsRejected(string line) =>
        AssertRejected(line, ProblemKind.WrongFieldCount);

    [Theory]
    [InlineData(",2026-01-15T12:00:00Z,20,50,1013,5")]
    [InlineData("ST-1,   ,20,50,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,1013,")]
    [InlineData(",,,,,")]
    public void Parse_EmptyField_IsRejected(string line) => AssertRejected(line, ProblemKind.EmptyField);

    [Theory]
    [InlineData("ST-1,2026-13-40,20,50,1013,5")]
    [InlineData("ST-1,2026-02-30T12:00:00Z,20,50,1013,5")] // no such day
    [InlineData("ST-1,2026-01-15T12:00:00,20,50,1013,5")] // no zone
    [InlineData("ST-1,2026-01-15T12:00:00+02:00,20,50,1013,5")] // not UTC
    [InlineData("ST-1,15/01/2026 12:00,20,50,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,abc,50,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,5 0,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,NaN,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,1013,5..0")]
    public void Parse_UnparsableValue_IsRejected(string line) => AssertRejected(line, ProblemKind.InvalidFormat);

    [Theory]
    [InlineData("12345678901234567,2026-01-15T12:00:00Z,20,50,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,60.1,50,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,-60.1,50,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,100.1,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,-0.1,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,869.9,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,1085.1,5")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,1013,-0.1")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,1013,120.1")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,20,50,1013,1e999")]
    public void Parse_ValueOutOfRange_IsRejected(string line) => AssertRejected(line, ProblemKind.OutOfRange);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Parse_EmptyLine_IsRejected(string line) => AssertRejected(line, ProblemKind.EmptyLine);

    [Theory]
    [InlineData("ST-2,2026-01-15T12:00:00Z,20,50,1013,5")]
    [InlineData("st-1,2026-01-15T12:00:00Z,20,50,1013,5")] // ids are case-sensitive
    public void Parse_OtherStation_IsRejected(string line) => AssertRejected(line, ProblemKind.StationMismatch);

    [Theory]
    [InlineData("ST-1,2026-01-15T12:00:00Z,-60,0,870,0")]
    [InlineData("ST-1,2026-01-15T12:00:00Z,60,100,1085,120")]
    [InlineData("ST-1,2026-01-15T12:00:00+00:00,20,50,1013,5")]
    [InlineData("ST-1,2026-01-15T12:00:00.123Z,20,50,1013,5")]
    [InlineData(" ST-1 , 2026-01-15T12:00:00Z , 20 , 50 , 1013 , 5 ")]
    public void Parse_UnusualButValidLine_IsAccepted(string line) => Assert.True(Parse(line).IsAccepted);

    [Fact]
    public void Parse_NoExpectedStation_AcceptsAnyStation() =>
        Assert.True(LineParser.Parse(ValidLine, 2, expectedStationId: null).IsAccepted);

    [Fact]
    public void Parse_CultureWithDecimalComma_StillReadsPoint()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            Assert.Equal(-3.5, Parse(ValidLine).Reading?.TemperatureC);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Parse_Null_Throws() => Assert.Throws<ArgumentNullException>(() => Parse(null!));
}
