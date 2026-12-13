namespace Net.Code.Graph.Algorithms.Structure;

/// <summary>
/// Represents a partitioning of vertices into connected components.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class ConnectedComponentsResult<TVertex>
    where TVertex : notnull
{
    private readonly Func<TVertex, int> _componentOf;

    internal ConnectedComponentsResult(
        IReadOnlyList<IReadOnlyList<TVertex>> components,
        IReadOnlyDictionary<TVertex, int> componentByVertex)
    {
        ArgumentNullException.ThrowIfNull(components);
        ArgumentNullException.ThrowIfNull(componentByVertex);

        Components = ReadOnly(components);
        _componentOf = vertex => componentByVertex.TryGetValue(vertex, out var index) ? index : -1;
    }

    internal ConnectedComponentsResult(IReadOnlyList<IReadOnlyList<TVertex>> components, Func<TVertex, int> componentOf)
    {
        Components = ReadOnly(components);
        _componentOf = componentOf;
    }

    /// <summary>
    /// Gets all discovered components.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<TVertex>> Components { get; }

    /// <summary>
    /// Gets the number of components.
    /// </summary>
    public int ComponentCount => Components.Count;

    /// <summary>
    /// Tries to get the component index for a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <param name="componentIndex">The component index when found.</param>
    /// <returns><see langword="true"/> when the vertex is present; otherwise <see langword="false"/>.</returns>
    public bool TryGetComponentIndex(TVertex vertex, out int componentIndex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        componentIndex = _componentOf(vertex);
        return componentIndex >= 0;
    }

    /// <summary>
    /// Gets the component index for a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The component index.</returns>
    public int GetComponentIndex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        var index = _componentOf(vertex);
        return index >= 0 ? index : throw new KeyNotFoundException($"The vertex '{vertex}' is not in the graph.");
    }

    private static IReadOnlyList<IReadOnlyList<TVertex>> ReadOnly(IReadOnlyList<IReadOnlyList<TVertex>> components)
    {
        var wrapped = new IReadOnlyList<TVertex>[components.Count];
        for (var i = 0; i < wrapped.Length; i++)
        {
            wrapped[i] = ReadOnlyResults.List(components[i]);
        }

        return ReadOnlyResults.List(wrapped);
    }
}
