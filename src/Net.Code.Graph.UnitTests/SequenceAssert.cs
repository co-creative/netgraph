namespace Net.Code.Graph.UnitTests;

/// <summary>
/// Compares nested collections and dictionaries as xUnit's <c>Assert.Equal</c> did: sequences item by item and in order,
/// dictionaries by their keys and values (TUnit's <c>IsEquivalentTo</c> compares the inner collections by reference).
/// </summary>
internal static class SequenceAssert
{
    public static async Task AreEqual<T>(IEnumerable<IEnumerable<T>> expected, IEnumerable<IEnumerable<T>> actual) =>
        await Assert.That(actual.Select(items => items.ToArray()).ToArray())
            .IsEquivalentTo(expected.Select(items => items.ToArray()).ToArray(), SequenceComparer<T>.Instance, CollectionOrdering.Matching);

    /// <summary>The same keys with the same values, in any order, as xUnit's <c>Assert.Equal</c> compared dictionaries.</summary>
    public static async Task AreEqual(IReadOnlyDictionary<string, string> expected, IReadOnlyDictionary<string, string> actual) =>
        await Assert.That(Sorted(actual)).IsEquivalentTo(Sorted(expected), CollectionOrdering.Matching);

    /// <summary>Dictionaries compared one by one, in order.</summary>
    public static async Task AreEqual(IEnumerable<IReadOnlyDictionary<string, string>> expected, IEnumerable<IReadOnlyDictionary<string, string>> actual) =>
        await AreEqual(expected.Select(Sorted), actual.Select(Sorted));

    /// <summary>Dictionaries of dictionaries: the same keys, each with an equal dictionary.</summary>
    public static async Task AreEqual(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> expected,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> actual)
    {
        await Assert.That(actual.Keys.Order(StringComparer.Ordinal)).IsEquivalentTo(expected.Keys.Order(StringComparer.Ordinal), CollectionOrdering.Matching);
        foreach (var (key, value) in expected)
        {
            await AreEqual(value, actual[key]);
        }
    }

    private static string[] Sorted(IReadOnlyDictionary<string, string> attributes) =>
        [.. attributes.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value)];

    private sealed class SequenceComparer<T> : IEqualityComparer<T[]>
    {
        public static readonly SequenceComparer<T> Instance = new();

        public bool Equals(T[]? x, T[]? y) => x is null ? y is null : y is not null && x.SequenceEqual(y);

        public int GetHashCode(T[] obj) => obj.Length;
    }
}
