namespace WeatherPipeline.Core.Reports;

/// <summary>One row of <see cref="TopRuleBreakersReport"/>.</summary>
/// <param name="RuleName">The rule.</param>
/// <param name="StationId">A station that broke it more often than, or as often as, any other.</param>
/// <param name="AlertCount">How often that station broke it.</param>
public sealed record TopRuleBreaker(string RuleName, string StationId, int AlertCount);
