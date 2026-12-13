namespace Net.Code.Graph.UnitTests;

/// <summary>Checks that a collection exposed by a result cannot be changed through a cast.</summary>
internal static class ReadOnlyAssert
{
    public static void Collection<T>(IReadOnlyCollection<T> items)
    {
        Assert.NotEmpty(items);
        Assert.False(items is T[], "The result exposes its array.");
        if (items is ICollection<T> collection)
        {
            Assert.True(collection.IsReadOnly, "The result exposes a mutable collection.");
            Assert.Throws<NotSupportedException>(() => collection.Add(items.First()));
        }
    }
}
