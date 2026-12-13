using System.Collections.ObjectModel;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.Algorithms;

/// <summary>
/// Wraps the collections that algorithm results expose, once, so that a caller cannot cast them back to an array,
/// list, set or dictionary and change the result.
/// </summary>
/// <remarks>
/// Each wrapper is allocated once, when the result is created; reads do not allocate. Collections that are already
/// read-only are returned unchanged.
/// </remarks>
internal static class ReadOnlyResults
{
    /// <summary>Returns a read-only view of <paramref name="items"/>.</summary>
    public static IReadOnlyList<T> List<T>(T[] items) => new ArrayView<T>(items, items.Length);

    /// <summary>Returns a read-only view of <paramref name="items"/>.</summary>
    public static IReadOnlyList<T> List<T>(IReadOnlyList<T> items) => items switch
    {
        T[] array => List(array),
        List<T> list => list.AsReadOnly(),
        _ => items,
    };

    /// <summary>Returns a read-only view of <paramref name="items"/>.</summary>
    public static IReadOnlyCollection<T> Collection<T>(IReadOnlyCollection<T> items) => items switch
    {
        T[] array => List(array),
        List<T> list => list.AsReadOnly(),
        HashSet<T> set => new ReadOnlySet<T>(set),
        _ => items,
    };

    /// <summary>Returns a read-only view of <paramref name="items"/>.</summary>
    public static IReadOnlyDictionary<TKey, TValue> Dictionary<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> items)
        where TKey : notnull =>
        items is Dictionary<TKey, TValue> dictionary ? dictionary.AsReadOnly() : items;
}
