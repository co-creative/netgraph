namespace Net.Code.Graph.Algorithms.Condensation;

/// <summary>
/// The condensation of a directed graph: every strongly (or weakly) connected component becomes one vertex, and an edge joins two
/// components when an edge of the original graph runs from the first to the second. The condensed graph is acyclic.
/// </summary>
/// <typeparam name="TVertex">The vertex type of the original graph.</typeparam>
/// <typeparam name="TEdge">The edge type of the original graph.</typeparam>
public sealed class CondensationResult<TVertex, TEdge>
    where TVertex : notnull
{
    private readonly Func<TVertex, int> _componentOf;

    internal CondensationResult(
        IReadOnlyList<IReadOnlyList<TVertex>> components,
        Func<TVertex, int> componentOf,
        IReadOnlyDirectedGraph<int, CondensedEdge<TEdge>> graph)
    {
        Components = ReadOnlyResults.List(components);
        _componentOf = componentOf;
        Graph = graph;
    }

    /// <summary>
    /// Gets the components, in topological order of the condensed graph: every condensed edge runs from a component
    /// to a later one. The index of a component in this list is its vertex in <see cref="Graph"/>.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<TVertex>> Components { get; }

    /// <summary>
    /// Gets the number of components, which is the number of vertices of <see cref="Graph"/>.
    /// </summary>
    public int ComponentCount => Components.Count;

    /// <summary>
    /// Gets the condensed graph. Its vertices are the component indexes <c>0</c> to <c>ComponentCount - 1</c>, in that
    /// order, and it has one edge for every ordered pair of components joined by at least one edge of the original
    /// graph, in the insertion order of the first such edge. Edges inside a component, self-loops included, are left
    /// out.
    /// </summary>
    public IReadOnlyDirectedGraph<int, CondensedEdge<TEdge>> Graph { get; }

    /// <summary>
    /// Tries to get the index of the component that contains a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <param name="componentIndex">The component index, or -1 when the vertex is not in the graph.</param>
    /// <returns><see langword="true"/> when the vertex is in the graph; otherwise <see langword="false"/>.</returns>
    public bool TryGetComponentIndex(TVertex vertex, out int componentIndex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        componentIndex = _componentOf(vertex);
        return componentIndex >= 0;
    }

    /// <summary>
    /// Gets the index of the component that contains a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The component index.</returns>
    /// <exception cref="KeyNotFoundException">The vertex is not in the graph.</exception>
    public int GetComponentIndex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        var index = _componentOf(vertex);
        return index >= 0 ? index : throw new KeyNotFoundException($"The vertex '{vertex}' is not in the graph.");
    }
}
