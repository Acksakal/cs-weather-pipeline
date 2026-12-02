using System.Globalization;
using System.Text;
using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.Generation;

/// <summary>Writes sample station files, with some lines broken on purpose.</summary>
public static class SampleDataGenerator
{
    private static readonly ProblemKind[] Kinds = Enum.GetValues<ProblemKind>();

    /// <summary>
    /// Writes one file per station into the directory, replacing files of the same name, and
    /// returns their paths. The directory is created if needed.
    /// </summary>
    public static IReadOnlyList<string> Generate(string directory, GeneratorSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentNullException.ThrowIfNull(settings);

        Directory.CreateDirectory(directory);
        // Everything random comes from this one object, so the seed decides the whole output.
        var random = new Random(settings.Seed);
        var paths = new List<string>(settings.StationCount);
        for (var number = 1; number <= settings.StationCount; number++)
        {
            var stationId = string.Create(CultureInfo.InvariantCulture, $"ST-{number:00}");
            var path = Path.Combine(directory, stationId + ".csv");
            WriteFile(path, stationId, settings, random);
            paths.Add(path);
        }
        return paths;
    }

    private static void WriteFile(string path, string stationId, GeneratorSettings settings, Random random)
    {
        // No byte order mark and a fixed line ending, so the bytes do not depend on the system.
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        using var writer = new StreamWriter(path, append: false, encoding);
        writer.NewLine = "\n";
        writer.WriteLine(StationFileFormat.Header);

        var simulator = new WeatherSimulator(stationId, random);
        var brokenSoFar = 0;
        for (var i = 0; i < settings.LinesPerStation; i++)
        {
            var line = Format(simulator.Next(settings.Start + i * settings.Interval));

            // Chance = broken lines still needed / lines still to write. This spreads them
            // randomly yet always ends with exactly the wanted number.
            var linesLeft = settings.LinesPerStation - i;
            if (random.Next(linesLeft) < settings.BrokenLinesPerStation - brokenSoFar)
            {
                // Taking the kinds in turn guarantees that every kind occurs.
                line = LineCorrupter.Corrupt(line, Kinds[brokenSoFar % Kinds.Length], random);
                brokenSoFar++;
            }
            writer.WriteLine(line);
        }
    }

    private static string Format(Reading reading) => string.Join(
        StationFileFormat.Separator,
        reading.StationId,
        reading.Timestamp.ToString(StationFileFormat.TimestampFormat, CultureInfo.InvariantCulture),
        Format(reading.TemperatureC),
        Format(reading.HumidityPct),
        Format(reading.PressureHPa),
        Format(reading.WindSpeedMs));

    // Invariant culture: some cultures would write 12,5 instead of 12.5.
    private static string Format(double value) => value.ToString("F1", CultureInfo.InvariantCulture);
}
