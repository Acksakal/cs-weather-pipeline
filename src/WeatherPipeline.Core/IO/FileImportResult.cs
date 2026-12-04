using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.IO;

/// <summary>The summary of one file's import.</summary>
/// <remarks>
/// A class, not a record: it holds a dictionary and a duration, so value equality would mislead.
/// </remarks>
public sealed class FileImportResult
{
    private static readonly ProblemKind[] Kinds = Enum.GetValues<ProblemKind>();

    /// <param name="filePath">The file.</param>
    /// <param name="accepted">Number of lines that became readings.</param>
    /// <param name="rejectedByKind">Number of refused lines per kind. Missing kinds count as zero.</param>
    /// <param name="duration">How long the import of this file took.</param>
    /// <param name="error">Why the file was stopped, or null if it was read to the end.</param>
    public FileImportResult(
        string filePath,
        long accepted,
        IReadOnlyDictionary<ProblemKind, long> rejectedByKind,
        TimeSpan duration,
        string? error)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(rejectedByKind);
        ArgumentOutOfRangeException.ThrowIfNegative(accepted);
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);

        // Every kind is present, so callers can print all six without checking.
        var copy = Kinds.ToDictionary(kind => kind, kind => rejectedByKind.GetValueOrDefault(kind));
        if (copy.Values.Any(count => count < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(rejectedByKind), "Counts cannot be negative.");
        }

        FilePath = filePath;
        Accepted = accepted;
        RejectedByKind = copy;
        Rejected = copy.Values.Sum();
        Duration = duration;
        Error = error;
    }

    public string FilePath { get; }

    /// <summary>Lines after the header that were read: always <see cref="Accepted"/> + <see cref="Rejected"/>.</summary>
    public long LinesRead => Accepted + Rejected;

    public long Accepted { get; }

    /// <summary>Always the sum of <see cref="RejectedByKind"/>.</summary>
    public long Rejected { get; }

    /// <summary>Has an entry for every kind, zero included.</summary>
    public IReadOnlyDictionary<ProblemKind, long> RejectedByKind { get; }

    public TimeSpan Duration { get; }

    public string? Error { get; }

    public bool IsComplete => Error is null;
}
