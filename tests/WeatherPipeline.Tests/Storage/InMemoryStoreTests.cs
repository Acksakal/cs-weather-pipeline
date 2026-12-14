using WeatherPipeline.Core.Models;
using WeatherPipeline.Core.Storage;

namespace WeatherPipeline.Tests.Storage;

public class InMemoryStoreTests
{
    private static readonly DateTimeOffset Noon = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static InMemoryStore<ReadingKey, Reading> CreateStore() => new(reading => reading.Key);

    private static Reading CreateReading(string stationId = "A", double temperature = 20) =>
        new(stationId, Noon, temperature, 50, 1013, 5);

    [Fact]
    public void Constructor_NullKeySelector_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new InMemoryStore<string, Station>(null!));

    [Fact]
    public void NewStore_IsEmpty()
    {
        var store = CreateStore();

        Assert.Equal(0, store.Count);
        Assert.Empty(store.GetAll());
    }

    [Fact]
    public void TryAdd_NewKey_StoresItem()
    {
        var store = CreateStore();
        var reading = CreateReading();

        Assert.True(store.TryAdd(reading));

        Assert.Equal(1, store.Count);
        Assert.True(store.TryGet(reading.Key, out var found));
        Assert.Same(reading, found);
    }

    [Fact]
    public void TryAdd_DuplicateKey_ReturnsFalseAndKeepsFirst() // FR-S3
    {
        var store = CreateStore();
        var first = CreateReading(temperature: 10);
        var second = CreateReading(temperature: 30);
        store.TryAdd(first);

        Assert.False(store.TryAdd(second));

        Assert.Equal(1, store.Count);
        Assert.True(store.TryGet(first.Key, out var found));
        Assert.Same(first, found);
    }

    [Fact]
    public void TryAdd_Null_Throws() =>
        Assert.Throws<ArgumentNullException>(() => CreateStore().TryAdd(null!));

    [Fact]
    public void TryGet_MissingKey_ReturnsFalseAndNull()
    {
        Assert.False(CreateStore().TryGet(new ReadingKey("missing", Noon), out var found));
        Assert.Null(found);
    }

    [Fact]
    public void Remove_ExistingKey_RemovesOnlyThatItem()
    {
        var store = CreateStore();
        var a = CreateReading("A");
        var b = CreateReading("B");
        store.TryAdd(a);
        store.TryAdd(b);

        Assert.True(store.Remove(a.Key));

        Assert.Equal(b, Assert.Single(store.GetAll()));
    }

    [Fact]
    public void Remove_MissingKey_ReturnsFalse() =>
        Assert.False(CreateStore().Remove(new ReadingKey("missing", Noon)));

    [Fact]
    public void GetAll_ReturnsEveryItem()
    {
        var store = CreateStore();
        store.TryAdd(CreateReading("A"));
        store.TryAdd(CreateReading("B"));

        // Sorted first, because the store promises no order.
        Assert.Equal(["A", "B"], store.GetAll().Select(reading => reading.StationId).Order());
    }

    [Fact]
    public void GetAll_ResultIsNotAffectedByLaterChanges()
    {
        var store = CreateStore();
        store.TryAdd(CreateReading("A"));
        var before = store.GetAll();

        store.TryAdd(CreateReading("B"));

        Assert.Single(before);
    }

    [Fact]
    public void Filter_ReturnsOnlyMatchingItems()
    {
        var store = CreateStore();
        store.TryAdd(CreateReading("cold", temperature: -5));
        store.TryAdd(CreateReading("hot", temperature: 35));

        var found = store.Filter(reading => reading.TemperatureC > 30);

        Assert.Equal("hot", Assert.Single(found).StationId);
    }

    [Fact]
    public void Filter_NothingMatches_ReturnsEmpty()
    {
        var store = CreateStore();
        store.TryAdd(CreateReading());

        Assert.Empty(store.Filter(_ => false));
    }

    [Fact]
    public void Filter_NullCondition_Throws() =>
        Assert.Throws<ArgumentNullException>(() => CreateStore().Filter(null!));

    [Fact]
    public void TryAdd_SameKeysFromManyThreads_StoresEachKeyOnce()
    {
        var store = CreateStore();
        var added = 0;

        ManyThreads.Run(8, _ =>
        {
            for (var i = 0; i < 5_000; i++)
            {
                if (store.TryAdd(CreateReading($"S{i}")))
                {
                    Interlocked.Increment(ref added);
                }
                if (i % 1_000 == 0)
                {
                    store.GetAll(); // listing while others add must not fail
                }
            }
        });

        Assert.Equal(5_000, store.Count);
        Assert.Equal(5_000, added); // exactly one thread succeeded for each key
    }

    [Fact]
    public void SameStoreType_WorksForStationsReadingsAndAlerts() // FR-S1
    {
        IStore<string, Station> stations = new InMemoryStore<string, Station>(station => station.Id);
        IStore<ReadingKey, Reading> readings = new InMemoryStore<ReadingKey, Reading>(reading => reading.Key);
        IStore<AlertKey, Alert> alerts = new InMemoryStore<AlertKey, Alert>(alert => alert.Key);
        var reading = CreateReading();
        var alert = new Alert("A", Noon, "HighWind", "Wind was 31 m/s");

        Assert.True(stations.TryAdd(new Station("A")));
        Assert.True(readings.TryAdd(reading));
        Assert.True(alerts.TryAdd(alert));

        Assert.True(stations.TryGet("A", out _));
        Assert.True(readings.TryGet(reading.Key, out _));
        Assert.True(alerts.TryGet(alert.Key, out _));
    }
}
