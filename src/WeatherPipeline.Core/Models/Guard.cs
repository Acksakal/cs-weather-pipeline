namespace WeatherPipeline.Core.Models;

/// <summary>Validation shared by the models, so each rule is written only once.</summary>
internal static class Guard
{
    private const int MaxStationIdLength = 16;

    public static string StationId(string value, string paramName)
    {
        NotBlank(value, paramName);
        if (value.Length > MaxStationIdLength)
        {
            throw new ArgumentException($"Station id must be 1 to {MaxStationIdLength} characters.", paramName);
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

    public static double InRange(double value, double min, double max, string paramName)
    {
        // Every comparison with NaN is false, so "value < min || value > max" would
        // accept NaN. Asking "is it inside?" and negating the answer rejects it.
        if (!(value >= min && value <= max))
        {
            throw new ArgumentOutOfRangeException(paramName, value, $"Value must be between {min} and {max}.");
        }
        return value;
    }
}
