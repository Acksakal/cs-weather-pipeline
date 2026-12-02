namespace WeatherPipeline.Core.Models;

/// <summary>
/// The valid values from the input specification. The models, the parser and the generator all
/// use these, so they cannot disagree about what is valid.
/// </summary>
public static class ReadingLimits
{
    public const int MaxStationIdLength = 16;

    public static readonly ValueRange TemperatureC = new(-60, 60);
    public static readonly ValueRange HumidityPct = new(0, 100);
    public static readonly ValueRange PressureHPa = new(870, 1085);
    public static readonly ValueRange WindSpeedMs = new(0, 120);
}
