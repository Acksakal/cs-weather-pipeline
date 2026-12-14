namespace WeatherPipeline.Core.IO;

/// <summary>Imports station files. The implementations differ only in how many they read at once.</summary>
public interface IStationFileImporter
{
    /// <summary>
    /// Returns when all files are done, with one result per path, in the order of the paths. An
    /// unusable file does not stop the others.
    /// </summary>
    /// <param name="paths">The files.</param>
    /// <param name="cancellation">
    /// Checked before every line. Cancelling is not an error for the caller: the results are still
    /// returned and say which files were finished. Readings delivered before it are kept.
    /// </param>
    /// <exception cref="ArgumentException">
    /// A path is null, empty or only whitespace. Thrown before any file is imported, so a bug in
    /// the caller has no half-done effects.
    /// </exception>
    IReadOnlyList<FileImportResult> Import(IEnumerable<string> paths, CancellationToken cancellation = default);
}
