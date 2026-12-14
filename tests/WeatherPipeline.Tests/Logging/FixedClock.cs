namespace WeatherPipeline.Tests.Logging;

/// <summary>A clock that always shows the same time, so a test knows what to expect.</summary>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
