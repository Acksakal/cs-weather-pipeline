namespace WeatherPipeline.Core.Processing;

/// <summary>Counts processed lines. Several threads may count and read at the same time.</summary>
public sealed class ImportProgress
{
    private long _lines;

    /// <summary>Lines accepted or rejected so far, in all files together.</summary>
    public long Lines => Interlocked.Read(ref _lines);

    /// <remarks>
    /// "_lines++" would be three steps: read, add, write. Two threads could read the same number
    /// and one of the two lines would be lost. Interlocked does it in one step.
    /// </remarks>
    public void AddLine() => Interlocked.Increment(ref _lines);
}
