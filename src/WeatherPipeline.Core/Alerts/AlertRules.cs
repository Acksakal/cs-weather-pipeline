using System.Globalization;

namespace WeatherPipeline.Core.Alerts;

/// <summary>
/// Ready-made rules. Each limit is a parameter (FR-E4), and each limit is part of the rule's
/// name, so two rules of the same kind with different limits do not share alert keys.
/// </summary>
public static class AlertRules
{
    /// <summary>Broken when the temperature is strictly above the limit.</summary>
    public static AlertRule TemperatureAbove(double limitC)
    {
        RequireNumber(limitC, nameof(limitC));
        return new AlertRule(
            $"TemperatureAbove({Format(limitC)})",
            context => context.Current.TemperatureC > limitC
                ? $"Temperature {Format(context.Current.TemperatureC)} °C is above {Format(limitC)} °C."
                : null);
    }

    /// <summary>Broken when the wind speed is strictly above the limit.</summary>
    public static AlertRule WindAbove(double limitMs)
    {
        RequireNumber(limitMs, nameof(limitMs));
        return new AlertRule(
            $"WindAbove({Format(limitMs)})",
            context => context.Current.WindSpeedMs > limitMs
                ? $"Wind {Format(context.Current.WindSpeedMs)} m/s is above {Format(limitMs)} m/s."
                : null);
    }

    /// <summary>
    /// Broken when a station's reading comes more than the limit after its previous one. The
    /// alert carries the time of the reading that ended the silence: that is when it was noticed.
    /// </summary>
    public static AlertRule SilentLongerThan(TimeSpan limit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(limit, TimeSpan.Zero);
        return new AlertRule(
            $"SilentLongerThan({limit:c})",
            context => context.Gap > limit
                ? $"No reading for {context.Gap:c} (since {context.Previous!.Timestamp:u}); the limit is {limit:c}."
                : null);
    }

    private static void RequireNumber(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "The limit must be a finite number.");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
