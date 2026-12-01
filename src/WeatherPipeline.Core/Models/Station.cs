namespace WeatherPipeline.Core.Models;

/// <summary>A weather station. The input files tell us nothing about it except its id.</summary>
public sealed record Station
{
    public Station(string id)
    {
        Id = Guard.StationId(id, nameof(id));
    }

    public string Id { get; }
}
