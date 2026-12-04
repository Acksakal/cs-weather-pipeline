using System.Buffers.Binary;
using WeatherPipeline.Core.Generation;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.Tests.IO;

public sealed class ReadingArchiveTests : IDisposable
{
    // Version (int32) comes right after the four magic bytes; the body starts after 16 bytes.
    private const int VersionOffset = 4;
    private const int BodyOffset = 16;

    private static readonly DateTimeOffset Noon = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private string ArchivePath => _directory.PathOf("readings.bin");

    private static List<Reading> SampleReadings() =>
    [
        new("ST-01", Noon, 20.1, 50.2, 1013.3, 5.4),
        new("ST-02", Noon, -60, 0, 870, 0),                   // lowest valid values
        new("ST-01", Noon.AddMinutes(1), 60, 100, 1085, 120), // highest valid values
        new("ÄÖÜ-é", Noon.AddTicks(1), 0.1 + 0.2, 33.333333333333336, 1000.000001, 1e-10), // any double, any text
        new("ST-02", Noon.AddMinutes(1), 15, 45, 1010, 3),
    ];

    private string SaveSample()
    {
        ReadingArchive.Save(ArchivePath, SampleReadings());
        return ArchivePath;
    }

    private static ArchiveException AssertRefused(string path)
    {
        var error = Assert.Throws<ArchiveException>(() => ReadingArchive.Load(path));
        Assert.Equal(path, error.FilePath);
        return error;
    }

    [Fact]
    public void RoundTrip_LoadedEqualsSaved_FieldForField() // FR-A1
    {
        var saved = SampleReadings();

        ReadingArchive.Save(ArchivePath, saved);
        var loaded = ReadingArchive.Load(ArchivePath);

        // Readings are records, so Equal compares every field. The order is kept as well.
        Assert.Equal(saved, loaded);
    }

    [Fact]
    public void RoundTrip_ImportedFile_GivesIdenticalStore() // FR-A1
    {
        var paths = SampleDataGenerator.Generate(_directory.PathOf("data"), new GeneratorSettings(2, 5_000, 0.1, seed: 7));
        var store = new InMemoryStore<ReadingKey, Reading>(reading => reading.Key);
        new StationFileImporter(reading => store.TryAdd(reading), _ => { }).Import(paths);

        ReadingArchive.Save(ArchivePath, store.GetAll());
        var loaded = ReadingArchive.Load(ArchivePath);

        Assert.Equal(9_000, loaded.Count);
        Assert.Equal(store.GetAll(), loaded);
    }

    [Fact]
    public void RoundTrip_NoReadings_GivesEmptyList()
    {
        ReadingArchive.Save(ArchivePath, []);

        Assert.Empty(ReadingArchive.Load(ArchivePath));
    }

    [Fact]
    public void Save_ExistingFile_IsReplacedAndNoTemporaryFileRemains()
    {
        SaveSample();

        ReadingArchive.Save(ArchivePath, SampleReadings().Take(1));

        Assert.Single(ReadingArchive.Load(ArchivePath));
        Assert.Equal(["readings.bin"], Directory.GetFiles(_directory.FullPath).Select(Path.GetFileName));
    }

    [Fact]
    public void Save_MissingDirectory_ThrowsArchiveException()
    {
        var path = _directory.PathOf(Path.Combine("missing", "readings.bin"));

        var error = Assert.Throws<ArchiveException>(() => ReadingArchive.Save(path, SampleReadings()));

        Assert.Equal(path, error.FilePath);
    }

    [Fact]
    public void Save_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => ReadingArchive.Save(ArchivePath, null!));
        Assert.Throws<ArgumentException>(() => ReadingArchive.Save(ArchivePath, [SampleReadings()[0], null!]));
        Assert.Throws<ArgumentException>(() => ReadingArchive.Save(" ", []));
    }

    [Fact]
    public void Load_MissingFile_IsRefused()
    {
        var error = AssertRefused(_directory.PathOf("missing.bin"));

        Assert.Contains("does not exist", error.Message);
    }

    [Theory] // FR-A3
    [InlineData(1)]            // the last byte of the checksum
    [InlineData(40)]           // in the middle of the readings
    [InlineData(200)]          // half the file
    public void Load_TruncatedFile_IsRefused(int bytesCut)
    {
        var path = SaveSample();
        var bytes = File.ReadAllBytes(path);
        File.WriteAllBytes(path, bytes[..^Math.Min(bytesCut, bytes.Length - 6)]);

        var error = AssertRefused(path);

        Assert.Contains("truncated", error.Message);
    }

    [Fact] // FR-A3
    public void Load_TruncatedInsideHeader_IsRefused()
    {
        var path = SaveSample();
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..10]);

        Assert.Contains("truncated", AssertRefused(path).Message);
    }

    [Theory] // FR-A3
    [InlineData(BodyOffset)]       // the station count
    [InlineData(BodyOffset + 30)]  // inside a reading
    [InlineData(-1)]               // the checksum itself
    public void Load_ChangedByte_IsRefusedAsCorrupted(int offset)
    {
        var path = SaveSample();
        var bytes = File.ReadAllBytes(path);
        var index = offset >= 0 ? offset : bytes.Length + offset;
        bytes[index] ^= 0x01; // flip a single bit
        File.WriteAllBytes(path, bytes);

        Assert.Contains("corrupted", AssertRefused(path).Message);
    }

    [Fact] // FR-A3
    public void Load_ExtraBytesAtTheEnd_IsRefusedAsCorrupted()
    {
        var path = SaveSample();
        File.AppendAllText(path, "x");

        Assert.Contains("corrupted", AssertRefused(path).Message);
    }

    [Fact] // FR-A3
    public void Load_StationTextFile_IsRefusedAsWrongType()
    {
        var path = _directory.WriteLines("ST-01.csv", StationFileFormat.Header, "ST-01,2026-01-15T12:00:00Z,20,50,1013,5");

        Assert.Contains("not a reading archive", AssertRefused(path).Message);
    }

    [Fact] // FR-A3
    public void Load_EmptyFile_IsRefusedAsWrongType()
    {
        var path = _directory.PathOf("empty.bin");
        File.WriteAllBytes(path, []);

        Assert.Contains("not a reading archive", AssertRefused(path).Message);
    }

    [Fact] // FR-A4
    public void Load_UnknownVersion_IsRefused()
    {
        var path = SaveSample();
        var bytes = File.ReadAllBytes(path);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(VersionOffset), ReadingArchive.FormatVersion + 1);
        File.WriteAllBytes(path, bytes);

        var error = AssertRefused(path);

        Assert.Contains($"version {ReadingArchive.FormatVersion + 1}", error.Message);
    }

    [Fact] // FR-A4
    public void Save_WritesTheFormatVersion()
    {
        var bytes = File.ReadAllBytes(SaveSample());

        Assert.Equal("WPAR"u8.ToArray(), bytes[..VersionOffset]);
        Assert.Equal(ReadingArchive.FormatVersion, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(VersionOffset)));
    }
}
