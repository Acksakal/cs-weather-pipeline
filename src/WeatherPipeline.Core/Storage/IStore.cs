using System.Diagnostics.CodeAnalysis;

namespace WeatherPipeline.Core.Storage;

/// <summary>Keyed storage for any kind of item. The order of listed items is not defined.</summary>
public interface IStore<TKey, TItem>
    where TKey : notnull
    where TItem : class
{
    int Count { get; }

    /// <summary>
    /// Adds the item and returns true. If its key is already stored, returns false and
    /// keeps the existing item unchanged.
    /// </summary>
    bool TryAdd(TItem item);

    /// <summary>Returns false, with a null item, when the key is not stored.</summary>
    bool TryGet(TKey key, [NotNullWhen(true)] out TItem? item);

    /// <summary>Returns false when the key is not stored.</summary>
    bool Remove(TKey key);

    /// <summary>Returns a copy: later changes to the store do not affect it.</summary>
    IReadOnlyList<TItem> GetAll();

    /// <summary>Returns a copy of the items for which the condition is true.</summary>
    IReadOnlyList<TItem> Filter(Func<TItem, bool> condition);
}
