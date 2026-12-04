using WeatherPipeline.Core.IO;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Tests.IO;

public sealed class FileImportResultTests
{
    [Fact]
    public void Constructor_MissingKinds_CountAsZeroAndTotalsAddUp()
    {
        var byKind = new Dictionary<ProblemKind, long> { [ProblemKind.EmptyLine] = 2, [ProblemKind.OutOfRange] = 3 };

        var result = new FileImportResult("a.csv", 10, byKind, TimeSpan.FromSeconds(1), error: null);

        Assert.Equal(Enum.GetValues<ProblemKind>(), result.RejectedByKind.Keys.Order());
        Assert.Equal(0, result.RejectedByKind[ProblemKind.EmptyField]);
        Assert.Equal(5, result.Rejected);
        Assert.Equal(15, result.LinesRead);
    }

    [Fact]
    public void Constructor_KeepsItsOwnCopy()
    {
        var byKind = new Dictionary<ProblemKind, long> { [ProblemKind.EmptyLine] = 2 };
        var result = new FileImportResult("a.csv", 0, byKind, TimeSpan.Zero, error: null);

        byKind[ProblemKind.EmptyLine] = 100;

        Assert.Equal(2, result.RejectedByKind[ProblemKind.EmptyLine]);
    }

    [Fact]
    public void Constructor_InvalidValues_Throw()
    {
        var none = new Dictionary<ProblemKind, long>();
        var negative = new Dictionary<ProblemKind, long> { [ProblemKind.EmptyLine] = -1 };

        Assert.Throws<ArgumentOutOfRangeException>(() => new FileImportResult("a.csv", -1, none, TimeSpan.Zero, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileImportResult("a.csv", 0, negative, TimeSpan.Zero, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileImportResult("a.csv", 0, none, TimeSpan.FromSeconds(-1), null));
        Assert.Throws<ArgumentNullException>(() => new FileImportResult(null!, 0, none, TimeSpan.Zero, null));
        Assert.Throws<ArgumentNullException>(() => new FileImportResult("a.csv", 0, null!, TimeSpan.Zero, null));
    }
}
