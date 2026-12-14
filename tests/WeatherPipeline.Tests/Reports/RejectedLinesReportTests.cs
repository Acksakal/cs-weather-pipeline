using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Parsing;
using WeatherPipeline.Core.Reports;

namespace WeatherPipeline.Tests.Reports;

public sealed class RejectedLinesReportTests
{
    private static FileImportResult Result(string path, Dictionary<ProblemKind, long> rejected, string? error = null) =>
        new(path, accepted: 10, rejected, TimeSpan.FromSeconds(1), error);

    [Fact]
    public void Create_KnownData_GivesEveryKindPerFile() // FR-R5
    {
        FileImportResult[] results =
        [
            Result("b.csv", new() { [ProblemKind.StationMismatch] = 4 }),
            Result("a.csv", new() { [ProblemKind.EmptyLine] = 2, [ProblemKind.WrongFieldCount] = 1 }),
        ];

        Assert.Equal(
            [
                new RejectedLineCount("a.csv", ProblemKind.WrongFieldCount, 1),
                new RejectedLineCount("a.csv", ProblemKind.EmptyField, 0),
                new RejectedLineCount("a.csv", ProblemKind.InvalidFormat, 0),
                new RejectedLineCount("a.csv", ProblemKind.OutOfRange, 0),
                new RejectedLineCount("a.csv", ProblemKind.EmptyLine, 2),
                new RejectedLineCount("a.csv", ProblemKind.StationMismatch, 0),
                new RejectedLineCount("b.csv", ProblemKind.WrongFieldCount, 0),
                new RejectedLineCount("b.csv", ProblemKind.EmptyField, 0),
                new RejectedLineCount("b.csv", ProblemKind.InvalidFormat, 0),
                new RejectedLineCount("b.csv", ProblemKind.OutOfRange, 0),
                new RejectedLineCount("b.csv", ProblemKind.EmptyLine, 0),
                new RejectedLineCount("b.csv", ProblemKind.StationMismatch, 4),
            ],
            RejectedLinesReport.Create(results));
    }

    [Fact]
    public void Create_SamePathTwice_AddsTheCounts()
    {
        var rows = RejectedLinesReport.Create(
        [
            Result("a.csv", new() { [ProblemKind.EmptyLine] = 2 }),
            Result("a.csv", new() { [ProblemKind.EmptyLine] = 3 }),
        ]);

        Assert.Equal(6, rows.Count);
        Assert.Contains(new RejectedLineCount("a.csv", ProblemKind.EmptyLine, 5), rows);
    }

    [Fact]
    public void Create_FileThatStoppedEarly_IsStillListed()
    {
        var rows = RejectedLinesReport.Create(
            [Result("a.csv", new() { [ProblemKind.OutOfRange] = 1 }, error: "The disk was removed.")]);

        Assert.Contains(new RejectedLineCount("a.csv", ProblemKind.OutOfRange, 1), rows);
    }

    [Fact]
    public void Create_NoFiles_IsEmpty() => Assert.Empty(RejectedLinesReport.Create([])); // FR-R7

    [Fact]
    public void Create_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => RejectedLinesReport.Create(null!));
}
