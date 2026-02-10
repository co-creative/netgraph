namespace Net.Code.Graph.Algorithms.Structure;

/// <summary>
/// Represents a partitioning of vertices into connected components.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class ConnectedComponentsResult<TVertex>
    where TVertex : notnull
{
    private readonly IReadOnlyDictionary<TVertex, int> _componentByVertex;

    internal ConnectedComponentsResult(
        IReadOnlyList<IReadOnlyList<TVertex>> components,
        IReadOnlyDictionary<TVertex, int> componentByVertex)
    {
        ArgumentNullException.ThrowIfNull(components);
        ArgumentNullException.ThrowIfNull(componentByVertex);

        Components = components;
        _componentByVertex = componentByVertex;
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
        return _componentByVertex.TryGetValue(vertex, out componentIndex);
    }

    /// <summary>
    /// Gets the component index for a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The component index.</returns>
    public int GetComponentIndex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _componentByVertex[vertex];
    }
}
