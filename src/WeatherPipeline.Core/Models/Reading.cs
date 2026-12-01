namespace WeatherPipeline.Core.Models;

/// <summary>
/// One measurement from one station. The constructor is the only way to set values and it
/// checks them all. The properties have no setter (not even <c>init</c>), so a valid reading
/// stays valid and a <c>with</c> expression cannot bypass the checks.
/// </summary>
public sealed record Reading
{
    public Reading(
        string stationId,
        DateTimeOffset timestamp,
        double temperatureC,
        double humidityPct,
        double pressureHPa,
        double windSpeedMs)
    {
        StationId = Guard.StationId(stationId, nameof(stationId));
        Timestamp = Guard.Utc(timestamp, nameof(timestamp));
        TemperatureC = Guard.InRange(temperatureC, -60, 60, nameof(temperatureC));
        HumidityPct = Guard.InRange(humidityPct, 0, 100, nameof(humidityPct));
        PressureHPa = Guard.InRange(pressureHPa, 870, 1085, nameof(pressureHPa));
        WindSpeedMs = Guard.InRange(windSpeedMs, 0, 120, nameof(windSpeedMs));
    }

    public string StationId { get; }
    public DateTimeOffset Timestamp { get; }
    public double TemperatureC { get; }
    public double HumidityPct { get; }
    public double PressureHPa { get; }
    public double WindSpeedMs { get; }

    /// <summary>Identifies this reading in storage.</summary>
    public ReadingKey Key => new(StationId, Timestamp);
}
