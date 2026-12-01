using System.Diagnostics.CodeAnalysis;

namespace WeatherPipeline.Core.Storage;

/// <summary>Stores items in a dictionary. Not safe for use from several threads at once.</summary>
public sealed class InMemoryStore<TKey, TItem> : IStore<TKey, TItem>
    where TKey : notnull
    where TItem : class
{
    private readonly Dictionary<TKey, TItem> _items = [];
    private readonly Func<TItem, TKey> _keySelector;

    /// <param name="keySelector">
    /// How to get an item's key. Apart from the types, this is all that differs between stations,
    /// readings and alerts, so it is passed in and the models need not know about storage.
    /// </param>
    public InMemoryStore(Func<TItem, TKey> keySelector)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        _keySelector = keySelector;
    }

    public int Count => _items.Count;

    public bool TryAdd(TItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return _items.TryAdd(_keySelector(item), item);
    }

    public bool TryGet(TKey key, [NotNullWhen(true)] out TItem? item) => _items.TryGetValue(key, out item);

    public bool Remove(TKey key) => _items.Remove(key);

    public IReadOnlyList<TItem> GetAll() => [.. _items.Values];

    public IReadOnlyList<TItem> Filter(Func<TItem, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return [.. _items.Values.Where(condition)];
    }
}
