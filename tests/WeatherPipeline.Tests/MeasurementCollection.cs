namespace WeatherPipeline.Tests;

/// <summary>
/// Tests that measure memory or time. They run alone, after the others, because memory figures
/// are for the whole process and other tests running at the same time would distort them.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class MeasurementCollection
{
    public const string Name = "Measurements";
}
