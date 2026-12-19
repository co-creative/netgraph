using Net.Code.Graph.Algorithms.Verification;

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

    /// <summary>
    /// Checks these components of a directed graph against <paramref name="graph"/> in O(V + E).
    /// </summary>
    /// <remarks>
    /// It checks that the components partition the vertices of the graph and that each one is connected. For
    /// <see cref="ComponentKind.Weak"/> components it checks that no edge joins two of them; for
    /// <see cref="ComponentKind.Strong"/> components it checks that every vertex of a component reaches its first
    /// vertex and is reached from it inside the component, and that the condensation is acyclic. Both prove the
    /// components maximal, and the claim is <see cref="CertificateClaim.Optimal"/>.
    /// </remarks>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to check against.</param>
    /// <param name="kind">Whether these are weak or strong components.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not a defined value.</exception>
    public VerificationResult<TVertex, TEdge> Verify<TEdge>(IReadOnlyDirectedGraph<TVertex, TEdge> graph, ComponentKind kind)
        where TEdge : IEdge<TVertex>
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "The component kind is not defined.");
        }

        return StructureChecker.CheckComponents(this, CheckGraph<TVertex, TEdge>.Of(graph), kind);
    }

    /// <summary>
    /// Checks these components of an undirected graph against <paramref name="graph"/> in O(V + E): they partition
    /// the vertices, each one is connected, and no edge joins two of them. The claim is
    /// <see cref="CertificateClaim.Optimal"/>.
    /// </summary>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph to check against.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    public VerificationResult<TVertex, TEdge> Verify<TEdge>(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TEdge : IEdge<TVertex> =>
        StructureChecker.CheckComponents(this, CheckGraph<TVertex, TEdge>.Of(graph), ComponentKind.Weak);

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
