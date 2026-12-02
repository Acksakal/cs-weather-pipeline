namespace WeatherPipeline.Tests;

/// <summary>A new, empty directory that is deleted when disposed, so tests cannot affect each other.</summary>
public sealed class TempDirectory : IDisposable
{
    public string FullPath { get; } = Directory.CreateTempSubdirectory("weather-tests-").FullName;

    public string PathOf(string name) => Path.Combine(FullPath, name);

    public string WriteLines(string name, params string[] lines)
    {
        var path = PathOf(name);
        File.WriteAllLines(path, lines);
        return path;
    }

    public void Dispose() => Directory.Delete(FullPath, recursive: true);
}
