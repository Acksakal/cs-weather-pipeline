namespace WeatherPipeline.App.Menu;

/// <summary>Asks the user for values. Pressing Enter accepts the default.</summary>
internal static class Prompt
{
    /// <exception cref="InputClosedException">There is no more input.</exception>
    public static string ReadLine() => Console.ReadLine()?.Trim() ?? throw new InputClosedException();

    /// <exception cref="UserInputException">Not a whole number in the range.</exception>
    public static int WholeNumber(string question, int defaultValue, int min, int max)
    {
        var text = Ask(question, defaultValue.ToString());
        return int.TryParse(text, out var value) && value >= min && value <= max
            ? value
            : throw new UserInputException($"'{text}' is not a whole number from {min} to {max}.");
    }

    /// <returns>The full path, so one file always has the same path in the reports.</returns>
    /// <exception cref="UserInputException">Not a usable path.</exception>
    public static string FilePath(string question, string defaultValue)
    {
        var text = Ask(question, defaultValue).Trim('"'); // Explorer's "Copy as path" adds quotes
        try
        {
            return Path.GetFullPath(text);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new UserInputException($"'{text}' is not a valid path.", e);
        }
    }

    private static string Ask(string question, string defaultValue)
    {
        Console.Write($"{question} [{defaultValue}]: ");
        var text = ReadLine();
        return text.Length == 0 ? defaultValue : text;
    }
}
