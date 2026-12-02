namespace WeatherPipeline.Core.Parsing;

/// <summary>Why a line was not accepted.</summary>
/// <param name="LineNumber">Position in the file. The header is line 1.</param>
/// <param name="Kind">The first problem found.</param>
/// <param name="RawText">The line exactly as read.</param>
/// <param name="Detail">A message for people, such as which field was wrong.</param>
public sealed record Rejection(long LineNumber, ProblemKind Kind, string RawText, string Detail);
