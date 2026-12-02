using WeatherPipeline.Core.Parsing;

namespace WeatherPipeline.Core.Generation;

/// <summary>What to generate. Equal settings produce identical files.</summary>
public sealed record GeneratorSettings
{
    private static readonly int KindCount = Enum.GetValues<ProblemKind>().Length;

    /// <param name="stationCount">How many files to write.</param>
    /// <param name="linesPerStation">Lines per file, broken ones included, header excluded.</param>
    /// <param name="brokenShare">From 0 (none) to 1 (all).</param>
    /// <param name="seed">Decides everything random.</param>
    /// <param name="start">Time of the first line. The default is a fixed date, not "now".</param>
    /// <param name="interval">Time between lines. The default is one minute.</param>
    public GeneratorSettings(
        int stationCount,
        int linesPerStation,
        double brokenShare,
        int seed,
        DateTimeOffset? start = null,
        TimeSpan? interval = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stationCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(linesPerStation);
        if (!(brokenShare >= 0 && brokenShare <= 1)) // written this way to refuse NaN
        {
            throw new ArgumentOutOfRangeException(nameof(brokenShare), brokenShare, "Must be from 0 to 1.");
        }

        StationCount = stationCount;
        LinesPerStation = linesPerStation;
        BrokenLinesPerStation = (int)Math.Round(linesPerStation * brokenShare);
        Seed = seed;
        Start = start ?? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        Interval = interval ?? TimeSpan.FromMinutes(1);

        if (brokenShare > 0 && BrokenLinesPerStation < KindCount)
        {
            throw new ArgumentException(
                $"The broken share gives {BrokenLinesPerStation} broken lines per file, but at least "
                + $"{KindCount} are needed to include every kind.",
                nameof(brokenShare));
        }
        if (Start.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Start must be UTC (offset zero).", nameof(start));
        }
        // Timestamps are written in whole seconds, so a shorter step would repeat them.
        if (Interval < TimeSpan.FromSeconds(1))
        {
            throw new ArgumentOutOfRangeException(nameof(interval), interval, "Must be at least one second.");
        }
        if ((DateTimeOffset.MaxValue - Start) / Interval < linesPerStation)
        {
            throw new ArgumentException("The last line would be later than the latest possible date.", nameof(interval));
        }
    }

    public int StationCount { get; }
    public int LinesPerStation { get; }
    public int BrokenLinesPerStation { get; }
    public int Seed { get; }
    public DateTimeOffset Start { get; }
    public TimeSpan Interval { get; }
}
