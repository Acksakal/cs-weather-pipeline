using System.Globalization;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.Generation;

/// <summary>Damages a valid line in a chosen way.</summary>
public static class LineCorrupter
{
    private const int TimestampIndex = 1;
    private const int FirstNumberIndex = 2;

    // In the order of the number fields in a line.
    private static readonly ValueRange[] NumberRanges =
    [
        ReadingLimits.TemperatureC,
        ReadingLimits.HumidityPct,
        ReadingLimits.PressureHPa,
        ReadingLimits.WindSpeedMs,
    ];

    /// <param name="line">A valid line.</param>
    /// <param name="kind">How to damage it.</param>
    /// <param name="random">Chooses which field to damage.</param>
    public static string Corrupt(string line, ProblemKind kind, Random random)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(random);

        var fields = line.Split(StationFileFormat.Separator);
        switch (kind)
        {
            case ProblemKind.WrongFieldCount:
                fields = random.Next(2) == 0 ? fields[..^1] : [.. fields, "extra"];
                break;
            case ProblemKind.EmptyField:
                fields[random.Next(fields.Length)] = random.Next(2) == 0 ? "" : "  ";
                break;
            case ProblemKind.InvalidFormat:
                var broken = random.Next(TimestampIndex, fields.Length);
                fields[broken] = broken == TimestampIndex ? "2026-13-40" : "abc";
                break;
            case ProblemKind.OutOfRange:
                var number = random.Next(NumberRanges.Length);
                var range = NumberRanges[number];
                var value = random.Next(2) == 0 ? range.Min - 10 : range.Max + 10;
                fields[FirstNumberIndex + number] = value.ToString("F1", CultureInfo.InvariantCulture);
                break;
            case ProblemKind.EmptyLine:
                return "";
            case ProblemKind.StationMismatch:
                fields[0] = fields[0] == "OTHER" ? "ANOTHER" : "OTHER";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown kind of problem.");
        }
        return string.Join(StationFileFormat.Separator, fields);
    }
}
