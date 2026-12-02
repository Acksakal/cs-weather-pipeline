using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Generation;

/// <summary>
/// Simulates the weather at one station. Each value depends on the previous one, so values
/// drift gradually. Temperature also follows a daily cycle.
/// </summary>
public sealed class WeatherSimulator
{
    private const double DailySwingC = 5;

    private readonly string _stationId;
    private readonly Random _random;
    private readonly double _usualTemperature;
    private double _temperatureDrift;
    private double _humidity = 60;
    private double _pressure = 1013;
    private double _wind = 5;

    public WeatherSimulator(string stationId, Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _stationId = stationId;
        _random = random;
        _usualTemperature = 5 + random.NextDouble() * 15;
    }

    /// <summary>Returns the next reading, rounded to one decimal like a real sensor.</summary>
    public Reading Next(DateTimeOffset timestamp)
    {
        _temperatureDrift = Step(_temperatureDrift, usual: 0, maxStep: 0.1);
        _humidity = Clamp(Step(_humidity, usual: 60, maxStep: 0.5), ReadingLimits.HumidityPct);
        _pressure = Clamp(Step(_pressure, usual: 1013, maxStep: 0.2), ReadingLimits.PressureHPa);
        _wind = Clamp(Step(_wind, usual: 5, maxStep: 0.3), ReadingLimits.WindSpeedMs);

        // Coldest at 03:00 and warmest at 15:00 UTC.
        var dailyCycle = DailySwingC * Math.Sin((timestamp.TimeOfDay.TotalHours - 9) / 24 * 2 * Math.PI);
        var temperature = Clamp(_usualTemperature + dailyCycle + _temperatureDrift, ReadingLimits.TemperatureC);

        return new Reading(
            _stationId, timestamp, Round(temperature), Round(_humidity), Round(_pressure), Round(_wind));
    }

    // A small random step, plus a weak pull towards the usual value that stops it wandering away.
    private double Step(double value, double usual, double maxStep) =>
        value + (_random.NextDouble() * 2 - 1) * maxStep + (usual - value) * 0.001;

    private static double Clamp(double value, ValueRange range) => Math.Clamp(value, range.Min, range.Max);

    // Adding zero turns "-0" into "0".
    private static double Round(double value) => Math.Round(value, 1) + 0.0;
}
