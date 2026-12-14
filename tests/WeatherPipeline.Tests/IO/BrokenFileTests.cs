using System.Text;
using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Tests.IO;

/// <summary>No input file, however broken, may crash the import (NFR-8).</summary>
public sealed class BrokenFileTests : IDisposable
{
    private const string ValidLine = "A,2026-01-15T12:00:00Z,20,50,1013,5";

    private readonly TempDirectory _directory = new();
    private readonly List<Rejection> _rejected = [];

    public void Dispose() => _directory.Dispose();

    private FileImportResult Import(byte[] content)
    {
        var path = _directory.PathOf("broken.csv");
        File.WriteAllBytes(path, content);
        return Assert.Single(new StationFileImporter(_ => { }, _rejected.Add).Import([path]));
    }

    private FileImportResult Import(string content) => Import(Encoding.UTF8.GetBytes(content));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RandomBytes_GiveASummary(bool validHeader)
    {
        var random = new Random(1); // a fixed seed, so every run tests the same files
        var header = Encoding.UTF8.GetBytes(validHeader ? StationFileFormat.Header + "\n" : "");
        for (var i = 0; i < 200; i++)
        {
            var garbage = new byte[random.Next(5_000)];
            random.NextBytes(garbage);

            var result = Import([.. header, .. garbage]);

            Assert.Equal(validHeader, result.IsComplete);
            Assert.Equal(0, result.Accepted);
        }
    }

    [Fact]
    public void DamagedLines_GiveASummary()
    {
        var random = new Random(1);
        const string characters = ",.-+:TZ0159eE \t\0\"°∞";
        var text = new StringBuilder(StationFileFormat.Header + "\n");
        for (var i = 0; i < 20_000; i++)
        {
            var line = ValidLine.ToCharArray();
            for (var change = random.Next(1, 4); change > 0; change--)
            {
                line[random.Next(line.Length)] = characters[random.Next(characters.Length)];
            }
            text.Append(line).Append('\n');
        }

        var result = Import(text.ToString());

        Assert.True(result.IsComplete);
        Assert.Equal(20_000, result.LinesRead);
    }

    [Fact]
    public void VeryLongLine_IsRejectedAndNotKept_AndTheImportGoesOn()
    {
        var result = Import($"{StationFileFormat.Header}\n{new string('x', 5_000_000)}\n{ValidLine}\n");

        Assert.True(result.IsComplete);
        Assert.Equal(1, result.Accepted);
        var rejection = Assert.Single(_rejected);
        Assert.Equal(ProblemKind.OutOfRange, rejection.Kind);
        Assert.Equal(2, rejection.LineNumber);
        Assert.Equal(StationFileFormat.MaxLineLength + 1, rejection.RawText.Length);
    }

    [Fact]
    public void LongestAllowedLine_IsStillRead()
    {
        var line = ValidLine.PadRight(StationFileFormat.MaxLineLength);

        Assert.Equal(1, Import($"{StationFileFormat.Header}\n{line}\n").Accepted);
        Assert.Equal(0, Import($"{StationFileFormat.Header}\n{line} \n").Accepted);
    }

    [Fact]
    public void VeryLongFirstLine_IsAWrongHeader() =>
        Assert.Contains("wrong header", Import(new string('\0', 5_000_000)).Error);

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void EveryLineEnding_GivesTheSameLines(string ending)
    {
        var text = string.Join(ending, StationFileFormat.Header, ValidLine, "", ValidLine);

        foreach (var content in new[] { text, text + ending }) // with and without one at the end
        {
            var result = Import(content);

            Assert.Equal(2, result.Accepted);
            Assert.Equal(1, result.RejectedByKind[ProblemKind.EmptyLine]);
        }
    }
}
