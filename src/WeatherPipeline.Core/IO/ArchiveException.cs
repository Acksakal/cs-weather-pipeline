namespace WeatherPipeline.Core.IO;

/// <summary>An archive cannot be written or loaded. The message is suitable for showing to the user.</summary>
public sealed class ArchiveException(string path, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string FilePath { get; } = path;
}
