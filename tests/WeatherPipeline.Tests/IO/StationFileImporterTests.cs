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

        Assert.Equal(new FileImportResult(paths[0], 9_000, 1_000, Error: null), result);
        Assert.True(result.IsComplete);
        Assert.Equal(9_000, _accepted.Count);
        Assert.Equal(1_000, _rejected.Count);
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

    [Fact]
    public void Import_HandlerThrows_IsNotHidden()
    {
        var path = WriteValidFile("A");
        var importer = new StationFileImporter(_ => throw new InvalidOperationException(), _ => { });

        Assert.Throws<InvalidOperationException>(() => importer.Import([path]));
    }

    [Fact]
    public void Constructor_NullHandler_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new StationFileImporter(null!, _ => { }));
        Assert.Throws<ArgumentNullException>(() => new StationFileImporter(_ => { }, null!));
    }
}
