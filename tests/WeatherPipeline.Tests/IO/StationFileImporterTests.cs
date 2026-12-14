using WeatherPipeline.Core.Generation;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Tests.IO;

public sealed class StationFileImporterTests : IDisposable
{
    private readonly TempDirectory _directory = new();
    private readonly List<Reading> _accepted = [];
    private readonly List<Rejection> _rejected = [];

    public void Dispose() => _directory.Dispose();

    private StationFileImporter CreateImporter() => new(_accepted.Add, _rejected.Add);

    private string WriteValidFile(string id) =>
        _directory.WriteLines(id + ".csv", StationFileFormat.Header, $"{id},2026-01-15T12:00:00Z,20,50,1013,5");

    [Fact]
    public void Import_TenPercentBroken_ReachesTheEnd() // FR-P2
    {
        var paths = SampleDataGenerator.Generate(_directory.FullPath, new GeneratorSettings(1, 10_000, 0.1, seed: 1));

        var result = Assert.Single(CreateImporter().Import(paths));

        Assert.True(result.IsComplete);
        Assert.Equal(paths[0], result.FilePath);
        Assert.Equal(10_000, result.LinesRead);
        Assert.Equal(9_000, result.Accepted);
        Assert.Equal(1_000, result.Rejected);
        // The generator takes the six kinds in turn: 1,000 = 4 × 167 + 2 × 166.
        Assert.Equal([167L, 167L, 167L, 167L, 166L, 166L], Enum.GetValues<ProblemKind>().Select(k => result.RejectedByKind[k]));
        Assert.Equal(9_000, _accepted.Count);
        Assert.Equal(1_000, _rejected.Count);
    }

    [Fact]
    public void Import_HandMadeFile_SummaryMatches() // FR-I2
    {
        var path = _directory.WriteLines(
            "a.csv",
            StationFileFormat.Header,
            "A,2026-01-15T12:00:00Z,20,50,1013,5",
            "",                                      // EmptyLine
            "A,2026-01-15T12:01:00Z,20,50,1013",     // WrongFieldCount
            "A,2026-01-15T12:02:00Z, ,50,1013,5",    // EmptyField
            "A,2026-01-15T12:03:00Z,abc,50,1013,5",  // InvalidFormat
            "A,2026-13-40T12:04:00Z,20,50,1013,5",   // InvalidFormat
            "A,2026-01-15T12:05:00Z,99,50,1013,5",   // OutOfRange
            "B,2026-01-15T12:06:00Z,20,50,1013,5",   // StationMismatch
            "A,2026-01-15T12:07:00Z,20,50,1013,5",
            "A,2026-01-15T12:08:00Z,20,50,1013,5");

        var result = Assert.Single(CreateImporter().Import([path]));

        Assert.True(result.IsComplete);
        Assert.Equal(10, result.LinesRead);
        Assert.Equal(3, result.Accepted);
        Assert.Equal(7, result.Rejected);
        Assert.Equal(
            new Dictionary<ProblemKind, long>
            {
                [ProblemKind.WrongFieldCount] = 1,
                [ProblemKind.EmptyField] = 1,
                [ProblemKind.InvalidFormat] = 2,
                [ProblemKind.OutOfRange] = 1,
                [ProblemKind.EmptyLine] = 1,
                [ProblemKind.StationMismatch] = 1,
            },
            result.RejectedByKind);
        Assert.Equal(result.LinesRead, result.Accepted + result.RejectedByKind.Values.Sum());
        Assert.True(result.Duration >= TimeSpan.Zero);
    }

    [Fact]
    public void Import_UnusableFile_SummaryHasErrorAndZeroCounts()
    {
        var path = _directory.WriteLines("wrong.csv", "something else", "A,2026-01-15T12:00:00Z,20,50,1013,5");

        var result = Assert.Single(CreateImporter().Import([path]));

        Assert.False(result.IsComplete);
        Assert.Contains("wrong header", result.Error);
        Assert.Equal(0, result.LinesRead);
        Assert.All(result.RejectedByKind.Values, count => Assert.Equal(0, count));
    }

    [Fact]
    public void Import_UnusableFiles_DoNotStopOtherFiles() // FR-P3
    {
        var first = WriteValidFile("A");
        var missing = _directory.PathOf("missing.csv");
        var wrongHeader = _directory.WriteLines("wrong.csv", "something else");
        var locked = WriteValidFile("LOCKED");
        var last = WriteValidFile("B");
        using var otherUser = new FileStream(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var results = CreateImporter().Import([first, missing, wrongHeader, locked, last]);

        Assert.Equal([first, missing, wrongHeader, locked, last], results.Select(result => result.FilePath));
        Assert.Equal([true, false, false, false, true], results.Select(result => result.IsComplete));
        Assert.Equal(["A", "B"], _accepted.Select(reading => reading.StationId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Import_BlankPath_ThrowsBeforeImportingAnything(string? blank)
    {
        var valid = WriteValidFile("A");

        Assert.Throws<ArgumentException>(() => CreateImporter().Import([valid, blank!]));

        Assert.Empty(_accepted);
    }

    [Fact]
    public void Import_HandlerThrows_IsNotHidden()
    {
        var path = WriteValidFile("A");
        var importer = new StationFileImporter(_ => throw new InvalidOperationException(), _ => { });

        Assert.Throws<InvalidOperationException>(() => importer.Import([path]));
    }

    [Fact]
    public void Import_CancelledPartWay_KeepsWhatWasDoneAndSaysWhatFinished() // FR-U3
    {
        using var cancellation = new CancellationTokenSource();
        var finished = WriteValidFile("A");
        var interrupted = SampleDataGenerator.Generate(_directory.PathOf("big"), new GeneratorSettings(1, 1_000, 0, seed: 1))[0];
        var notStarted = WriteValidFile("B");
        var importer = new StationFileImporter(
            reading =>
            {
                _accepted.Add(reading);
                if (_accepted.Count == 11) // one from the first file, ten from the second
                {
                    cancellation.Cancel();
                }
            },
            _rejected.Add);

        var results = importer.Import([finished, interrupted, notStarted], cancellation.Token);

        Assert.Equal([finished, interrupted, notStarted], results.Select(result => result.FilePath));
        Assert.Equal([1L, 10L, 0L], results.Select(result => result.LinesRead));
        Assert.Equal([true, false, false], results.Select(result => result.IsComplete));
        Assert.All(results.Skip(1), result => Assert.Contains("cancelled", result.Error));
        Assert.Equal(11, _accepted.Count); // the summary matches what was delivered
    }

    [Fact]
    public void Import_CancelledAfterTheLastLine_IsComplete()
    {
        using var cancellation = new CancellationTokenSource();
        var importer = new StationFileImporter(_ => cancellation.Cancel(), _ => { });

        Assert.True(Assert.Single(importer.Import([WriteValidFile("A")], cancellation.Token)).IsComplete);
    }

    [Fact]
    public void Import_RejectionSaysWhichFile()
    {
        var path = _directory.WriteLines("a.csv", StationFileFormat.Header, "broken");

        CreateImporter().Import([path]);

        Assert.Equal(path, Assert.Single(_rejected).FilePath);
    }

    [Fact]
    public void Constructor_NullHandler_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new StationFileImporter(null!, _ => { }));
        Assert.Throws<ArgumentNullException>(() => new StationFileImporter(_ => { }, null!));
    }
}
