using System.Diagnostics.CodeAnalysis;

namespace WeatherPipeline.Core.Storage;

/// <summary>Stores items in a dictionary. Safe to use from several threads at once.</summary>
/// <remarks>
/// A lock around a normal dictionary, not a <c>ConcurrentDictionary</c>: that one makes an extra
/// object per item, and the garbage collection of those cost more time than waiting for the lock
/// (measured, see the README).
/// </remarks>
public sealed class InMemoryStore<TKey, TItem> : IStore<TKey, TItem>
    where TKey : notnull
    where TItem : class
{
    private readonly Lock _lock = new(); // held whenever _items is used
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

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _items.Count;
            }
        }
    }

    public bool TryAdd(TItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var key = _keySelector(item);
        lock (_lock)
        {
            return _items.TryAdd(key, item);
        }
    }

    public bool TryGet(TKey key, [NotNullWhen(true)] out TItem? item)
    {
        lock (_lock)
        {
            return _items.TryGetValue(key, out item);
        }
    }

    public bool Remove(TKey key)
    {
        lock (_lock)
        {
            return _items.Remove(key);
        }
    }

    public IReadOnlyList<TItem> GetAll()
    {
        lock (_lock)
        {
            return [.. _items.Values];
        }
    }

    public IReadOnlyList<TItem> Filter(Func<TItem, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        // The condition is the caller's code and may be slow, so it runs on a copy, outside the lock.
        return [.. GetAll().Where(condition)];
    }
}
