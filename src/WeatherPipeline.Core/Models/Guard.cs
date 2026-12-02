namespace WeatherPipeline.Core.Models;

/// <summary>Validation shared by the models, so each rule is written only once.</summary>
internal static class Guard
{
    public static string StationId(string value, string paramName)
    {
        NotBlank(value, paramName);
        if (value.Length > ReadingLimits.MaxStationIdLength)
        {
            throw new ArgumentException(
                $"Station id must be 1 to {ReadingLimits.MaxStationIdLength} characters.", paramName);
        }
        return value;
    }

    public static string NotBlank(string value, string paramName)
    {
        // Throws for null, "" and whitespace-only text.
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        return value;
    }

    public static DateTimeOffset Utc(DateTimeOffset value, string paramName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Timestamp must be UTC (offset zero).", paramName);
        }
        return value;
    }

    public static double InRange(double value, ValueRange range, string paramName)
    {
        if (!range.Contains(value))
        {
            throw new ArgumentOutOfRangeException(
                paramName, value, $"Value must be between {range.Min} and {range.Max}.");
        }
        return value;
    }
}
