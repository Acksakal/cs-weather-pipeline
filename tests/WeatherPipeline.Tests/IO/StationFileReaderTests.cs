using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Tests.IO;

// xUnit creates a new instance of this class, and so a new directory, for every test.
public sealed class StationFileReaderTests : IDisposable
{
    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private static string Line(string id, int minute = 0) => $"{id},2026-01-15T12:{minute:00}:00Z,20,50,1013,5";

    private static StationFileException AssertUnusable(string path)
    {
        var error = Assert.Throws<StationFileException>(() => StationFileReader.Read(path).ToList());
        Assert.Equal(path, error.FilePath);
        return error;
    }

    [Fact]
    public void Read_LineNumbersMatchTheFile()
    {
        var path = _directory.WriteLines("a.csv", StationFileFormat.Header, Line("A"), "", "junk", Line("A", 1));

        var results = StationFileReader.Read(path).ToList();

        Assert.Equal([true, false, false, true], results.Select(result => result.IsAccepted));
        Assert.Equal([3L, 4L], results.Where(r => !r.IsAccepted).Select(r => r.Rejection!.LineNumber));
    }

    [Fact]
    public void Read_WrongStationOnFirstLine_RejectsOnlyThatLine()
    {
        var path = _directory.WriteLines("a.csv", StationFileFormat.Header, Line("B"), Line("A", 1), Line("A", 2));

        var results = StationFileReader.Read(path).ToList();

        Assert.Equal([false, true, true], results.Select(result => result.IsAccepted));
        Assert.Equal(ProblemKind.StationMismatch, results[0].Rejection?.Kind);
    }

    [Fact]
    public void Read_WrongStationLateInFile_IsRejected()
    {
        string[] lines = [StationFileFormat.Header, .. Enumerable.Repeat(Line("A"), 300), Line("B")];

        var results = StationFileReader.Read(_directory.WriteLines("a.csv", lines)).ToList();

        Assert.Equal(301, results.Count);
        Assert.Equal(new Rejection(302, ProblemKind.StationMismatch, Line("B"), "Expected station 'A'."), results[^1].Rejection);
    }

    [Fact]
    public void Read_NoUsableIdAtTheStart_FirstReadingDecides()
    {
        string[] lines = [StationFileFormat.Header, .. Enumerable.Repeat("junk", 150), Line("A"), Line("B", 1)];

        var results = StationFileReader.Read(_directory.WriteLines("a.csv", lines)).ToList();

        Assert.True(results[^2].IsAccepted);
        Assert.Equal(ProblemKind.StationMismatch, results[^1].Rejection?.Kind);
    }

    [Fact]
    public void Read_HeaderOnly_GivesNothing() =>
        Assert.Empty(StationFileReader.Read(_directory.WriteLines("a.csv", StationFileFormat.Header)));

    [Fact]
    public void Read_ByteOrderMarkAndWindowsLineEndings_AreAccepted()
    {
        var path = _directory.PathOf("a.csv");
        File.WriteAllText(path, $"{StationFileFormat.Header}\r\n{Line("A")}\r\n", new System.Text.UTF8Encoding(true));

        Assert.True(Assert.Single(StationFileReader.Read(path)).IsAccepted);
    }

    [Fact]
    public void Read_BinaryJunkAfterHeader_IsRejectedLineByLine()
    {
        var path = _directory.PathOf("a.csv");
        var junk = new byte[10_000];
        new Random(1).NextBytes(junk);
        File.WriteAllBytes(path, [.. System.Text.Encoding.UTF8.GetBytes(StationFileFormat.Header + "\n"), .. junk]);

        Assert.All(StationFileReader.Read(path), result => Assert.False(result.IsAccepted));
    }

    [Fact]
    public void Read_MissingFile_Throws() =>
        Assert.Contains("does not exist", AssertUnusable(_directory.PathOf("missing.csv")).Message);

    [Fact]
    public void Read_MissingDirectory_Throws() =>
        Assert.Contains("does not exist", AssertUnusable(_directory.PathOf(Path.Combine("missing", "a.csv"))).Message);

    [Fact]
    public void Read_LockedFile_Throws()
    {
        var path = _directory.WriteLines("a.csv", StationFileFormat.Header);
        using var otherUser = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Contains("cannot be opened", AssertUnusable(path).Message);
    }

    [Fact]
    public void Read_PathIsDirectory_Throws() => AssertUnusable(_directory.FullPath);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Read_BlankPath_IsABugNotABadFile(string path) =>
        // Thrown at the call, before any looping: the result is never enumerated here.
        Assert.Throws<ArgumentException>(() => StationFileReader.Read(path));

    [Fact]
    public void Read_NullPath_IsABugNotABadFile() =>
        Assert.Throws<ArgumentNullException>(() => StationFileReader.Read(null!));

    [Fact]
    public void Read_EmptyFile_Throws() =>
        Assert.Contains("no header", AssertUnusable(_directory.WriteLines("a.csv")).Message);

    [Fact]
    public void Read_WrongHeader_Throws() =>
        Assert.Contains("wrong header", AssertUnusable(_directory.WriteLines("a.csv", "Id,Time", Line("A"))).Message);

    [Fact]
    public void Read_HeaderMissing_Throws() => AssertUnusable(_directory.WriteLines("a.csv", Line("A")));

    [Fact]
    public void Read_StoppedEarly_ClosesFile()
    {
        var path = _directory.WriteLines("a.csv", StationFileFormat.Header, Line("A"), Line("A", 1));

        _ = StationFileReader.Read(path).First();

        File.Delete(path); // would fail on Windows if the file were still open
        Assert.False(File.Exists(path));
    }
}
