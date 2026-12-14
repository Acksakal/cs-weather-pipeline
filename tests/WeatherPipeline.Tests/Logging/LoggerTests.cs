using System.Text;
using WeatherPipeline.Core.Logging;

namespace WeatherPipeline.Tests.Logging;

public sealed class LoggerTests
{
    private static readonly DateTimeOffset Noon = new(2026, 1, 15, 12, 0, 0, 250, TimeSpan.Zero);

    private readonly List<LogEntry> _entries = []; // the caller chooses the destination (FR-L3)

    [Fact]
    public void Log_FromTenThreads_KeepsEveryEntryWhole() // FR-L1
    {
        var text = new StringBuilder(); // neither it nor the list is thread-safe: the logger must be
        var logger = new Logger(entry =>
        {
            _entries.Add(entry);
            foreach (var character in entry.Message) // in pieces, so entries would mix without a lock
            {
                text.Append(character);
            }
            text.Append('\n');
        });

        ManyThreads.Run(10, thread =>
        {
            for (var i = 0; i < 10_000; i++)
            {
                logger.Info($"thread {thread} message {i}");
            }
        });

        var expected = Enumerable.Range(0, 10)
            .SelectMany(thread => Enumerable.Range(0, 10_000).Select(i => $"thread {thread} message {i}"))
            .ToHashSet();
        var lines = text.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(100_000, _entries.Count);
        Assert.Equal(100_000, lines.Length);
        Assert.True(expected.SetEquals(lines));
        Assert.True(expected.SetEquals(_entries.Select(entry => entry.Message)));
    }

    [Fact]
    public void Log_EntryHasTimeSeverityAndMessage() // FR-L2
    {
        var logger = new Logger(_entries.Add, new FixedClock(Noon));

        logger.Info("started");
        logger.Warning("odd");
        logger.Error("failed");

        Assert.Equal(
            [
                new LogEntry(Noon, LogSeverity.Info, "started"),
                new LogEntry(Noon, LogSeverity.Warning, "odd"),
                new LogEntry(Noon, LogSeverity.Error, "failed"),
            ],
            _entries);
    }

    [Fact]
    public void Entry_AsText_IsOneLine()
    {
        var entry = new LogEntry(Noon, LogSeverity.Warning, "first\r\nsecond\nthird");

        Assert.Equal("2026-01-15T12:00:00.250Z Warning first second third", entry.ToString());
    }

    [Fact]
    public void Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Logger(null!));
        Assert.Throws<ArgumentNullException>(() => new Logger(_entries.Add).Info(null!));
    }
}
