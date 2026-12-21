namespace Net.Code.Graph.UnitTests;

/// <summary>Checks that a collection exposed by a result cannot be changed through a cast.</summary>
internal static class ReadOnlyAssert
{
    public static async Task Collection<T>(IReadOnlyCollection<T> items)
    {
        await Assert.That(items).IsNotEmpty();
        await Assert.That(items is T[]).IsFalse().Because("The result exposes its array.");
        if (items is ICollection<T> collection)
        {
            await Assert.That(collection.IsReadOnly).IsTrue().Because("The result exposes a mutable collection.");
            Assert.ThrowsExactly<NotSupportedException>(() => collection.Add(items.First()));
        }
    }
}
