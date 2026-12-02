namespace WeatherPipeline.Core.IO;

/// <summary>What happened to one file.</summary>
/// <param name="FilePath">The file.</param>
/// <param name="Accepted">Number of lines that became readings.</param>
/// <param name="Rejected">Number of lines that were refused.</param>
/// <param name="Error">Why the file was stopped, or null if it was read to the end.</param>
public sealed record FileImportResult(string FilePath, long Accepted, long Rejected, string? Error)
{
    public bool IsComplete => Error is null;
}
