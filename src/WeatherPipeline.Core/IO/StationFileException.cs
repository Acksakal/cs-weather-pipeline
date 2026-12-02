namespace WeatherPipeline.Core.IO;

/// <summary>A whole file cannot be used. The message is suitable for showing to the user.</summary>
public sealed class StationFileException(string path, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string FilePath { get; } = path;
}
