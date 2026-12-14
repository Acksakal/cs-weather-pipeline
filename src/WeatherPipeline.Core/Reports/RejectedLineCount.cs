using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.Reports;

/// <summary>One row of <see cref="RejectedLinesReport"/>.</summary>
public sealed record RejectedLineCount(string FilePath, ProblemKind Kind, long Count);
