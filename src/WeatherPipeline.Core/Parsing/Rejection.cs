namespace WeatherPipeline.Core.Parsing;

/// <summary>Why a line was not accepted.</summary>
/// <param name="LineNumber">Position in the file. The header is line 1.</param>
/// <param name="Kind">The first problem found.</param>
/// <param name="RawText">The line as read, cut off if it is longer than <see cref="StationFileFormat.MaxLineLength"/>.</param>
/// <param name="Detail">A message for people, such as which field was wrong.</param>
public sealed record Rejection(long LineNumber, ProblemKind Kind, string RawText, string Detail)
{
    /// <summary>The file the line is in. Set by the importer, because the parser sees only the line.</summary>
    public string? FilePath { get; init; }
}
