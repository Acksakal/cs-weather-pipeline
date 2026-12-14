using WeatherPipeline.Core.Generation;

namespace WeatherPipeline.App.Menu;

/// <summary>Writes sample station files.</summary>
internal sealed class GenerateCommand
{
    public void Run()
    {
        var directory = Prompt.FilePath("Folder", Defaults.DataDirectory);
        var stationCount = Prompt.WholeNumber("Number of stations", 5, 1, 100);
        var lines = Prompt.WholeNumber("Lines per station", 100_000, 1, 10_000_000);
        var brokenPercent = Prompt.WholeNumber("Broken lines in percent", 10, 0, 100);
        var seed = Prompt.WholeNumber("Seed", 42, 0, int.MaxValue);

        var paths = SampleDataGenerator.Generate(directory, CreateSettings(stationCount, lines, brokenPercent, seed));

        Console.WriteLine($"{paths.Count} files written to {directory}");
    }

    private static GeneratorSettings CreateSettings(int stationCount, int lines, int brokenPercent, int seed)
    {
        try
        {
            return new GeneratorSettings(stationCount, lines, brokenPercent / 100.0, seed);
        }
        catch (ArgumentException e)
        {
            // Each number is fine alone, but not together: too few broken lines for all six kinds.
            throw new UserInputException(
                $"{brokenPercent}% of {lines:N0} lines is too few broken lines to include every kind of problem. "
                + "Use more lines, a higher percentage, or 0%.", e);
        }
    }
}
