using System.Globalization;
using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Core.Parsing;

/// <summary>
/// Turns one line into a reading or a rejection. A bad line is expected input, so it is returned
/// as a value and never thrown as an exception.
/// </summary>
public static class LineParser
{
    // Both spellings of UTC, with optional fractions of a second. A time without a zone is
    // refused, because guessing the zone could silently shift it.
    private static readonly string[] TimestampFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'+00:00'",
    ];

    /// <param name="line">The text of the line.</param>
    /// <param name="lineNumber">Reported in a rejection.</param>
    /// <param name="expectedStationId">The station this file belongs to, or null to accept any station.</param>
    public static ParseResult Parse(string line, long lineNumber, string? expectedStationId)
    {
        ArgumentNullException.ThrowIfNull(line);

        ParseResult Reject(ProblemKind kind, string detail) =>
            ParseResult.Rejected(new Rejection(lineNumber, kind, line, detail));

        if (string.IsNullOrWhiteSpace(line))
        {
            return Reject(ProblemKind.EmptyLine, "The line is empty.");
        }

        if (line.Length > StationFileFormat.MaxLineLength)
        {
            return Reject(
                ProblemKind.OutOfRange, $"The line is longer than {StationFileFormat.MaxLineLength} characters.");
        }

        var fields = line.Split(StationFileFormat.Separator, StringSplitOptions.TrimEntries);
        if (fields.Length != StationFileFormat.FieldCount)
        {
            return Reject(
                ProblemKind.WrongFieldCount,
                $"Expected {StationFileFormat.FieldCount} fields but found {fields.Length}.");
        }

        if (fields.Contains(""))
        {
            return Reject(ProblemKind.EmptyField, "At least one field is empty.");
        }

        // All formats are checked before any range, so the kind does not depend on field order.
        var stationId = fields[0];
        if (!TryParseTimestamp(fields[1], out var timestamp))
        {
            return Reject(ProblemKind.InvalidFormat, "Timestamp is not an ISO 8601 UTC date-time.");
        }
        if (!TryParseNumber(fields[2], out var temperature))
        {
            return Reject(ProblemKind.InvalidFormat, "TemperatureC is not a number.");
        }
        if (!TryParseNumber(fields[3], out var humidity))
        {
            return Reject(ProblemKind.InvalidFormat, "HumidityPct is not a number.");
        }
        if (!TryParseNumber(fields[4], out var pressure))
        {
            return Reject(ProblemKind.InvalidFormat, "PressureHPa is not a number.");
        }
        if (!TryParseNumber(fields[5], out var wind))
        {
            return Reject(ProblemKind.InvalidFormat, "WindSpeedMs is not a number.");
        }

        if (stationId.Length > ReadingLimits.MaxStationIdLength)
        {
            return Reject(
                ProblemKind.OutOfRange,
                $"StationId is longer than {ReadingLimits.MaxStationIdLength} characters.");
        }
        if (!ReadingLimits.TemperatureC.Contains(temperature))
        {
            return Reject(ProblemKind.OutOfRange, "TemperatureC is out of range.");
        }
        if (!ReadingLimits.HumidityPct.Contains(humidity))
        {
            return Reject(ProblemKind.OutOfRange, "HumidityPct is out of range.");
        }
        if (!ReadingLimits.PressureHPa.Contains(pressure))
        {
            return Reject(ProblemKind.OutOfRange, "PressureHPa is out of range.");
        }
        if (!ReadingLimits.WindSpeedMs.Contains(wind))
        {
            return Reject(ProblemKind.OutOfRange, "WindSpeedMs is out of range.");
        }

        if (expectedStationId is not null && stationId != expectedStationId)
        {
            return Reject(ProblemKind.StationMismatch, $"Expected station '{expectedStationId}'.");
        }

        return ParseResult.Accepted(
            new Reading(stationId, timestamp, temperature, humidity, pressure, wind));
    }

    private static bool TryParseTimestamp(string text, out DateTimeOffset value) =>
        DateTimeOffset.TryParseExact(
            text,
            TimestampFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out value);

    // TryParse accepts the word "NaN", which is not a number.
    private static bool TryParseNumber(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && !double.IsNaN(value);
}
