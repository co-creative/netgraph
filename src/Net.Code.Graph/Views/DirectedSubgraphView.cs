using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// A read-only view of the part of a directed graph whose vertices and edges match predicates.
/// </summary>
/// <remarks>
/// The view reads the graph it was made from: later changes to that graph show in the view, and algorithms run on it like on any other graph. An edge is in the view when it matches the edge predicate and both of its endpoints match the vertex predicate. The predicates should depend only on their argument: they run when the view is first used after the graph changes, and the view builds its own adjacency index then, in O(V + E), without copying vertex or edge objects.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type of the underlying graph.</typeparam>
public sealed class DirectedSubgraphView<TVertex, TEdge> :
    IReadOnlyDirectedGraph<TVertex, TEdge>,
    ITopologyProvider<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _source;
    private readonly ViewTopology<TVertex, TEdge, TEdge> _topology;

    internal DirectedSubgraphView(IReadOnlyDirectedGraph<TVertex, TEdge> source, Predicate<TVertex>? vertexPredicate, Predicate<TEdge>? edgePredicate)
    {
        _source = source;
        _topology = new(() => Topology<TVertex, TEdge>.Of(source), topology => topology.Filter(vertexPredicate, edgePredicate));
    }

    /// <summary>Gets the graph this view reads.</summary>
    public IReadOnlyDirectedGraph<TVertex, TEdge> Graph => _source;

    /// <summary>Gets the comparer that defines vertex identity; the same as the underlying graph's.</summary>
    public IEqualityComparer<TVertex> VertexComparer => _source.VertexComparer;

    /// <summary>Gets the vertices of the view, in the order of the underlying graph.</summary>
    public IReadOnlyList<TVertex> Vertices => ViewTopology<TVertex, TEdge, TEdge>.VerticesOf(_topology.Get());

    /// <summary>Gets the edges of the view, in the order of the underlying graph.</summary>
    public IReadOnlyList<TEdge> Edges => ViewTopology<TVertex, TEdge, TEdge>.EdgesOf(_topology.Get());

    IEnumerable<TVertex> IReadOnlyDirectedGraph<TVertex, TEdge>.Vertices => Vertices;

    IEnumerable<TEdge> IReadOnlyDirectedGraph<TVertex, TEdge>.Edges => Edges;

    /// <summary>Gets the number of vertices in the view.</summary>
    public int VertexCount => _topology.Get().VertexCount;

    /// <summary>Gets the number of edges in the view.</summary>
    public int EdgeCount => _topology.Get().EdgeCount;

    /// <summary>Determines whether the view contains a vertex.</summary>
    /// <param name="vertex">The vertex to check.</param>
    /// <returns><see langword="true"/> when the vertex is in the view; otherwise <see langword="false"/>.</returns>
    public bool ContainsVertex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _topology.Get().TryGetId(vertex, out _);
    }

    Topology<TVertex, TEdge> ITopologyProvider<TVertex, TEdge>.GetTopology() => _topology.Get();

    /// <summary>Gets the edges that leave a vertex in the view, in insertion order.</summary>
    /// <param name="vertex">The source vertex.</param>
    /// <returns>Outgoing edges; empty when the vertex is not in the view.</returns>
    public IEnumerable<TEdge> OutEdges(TVertex vertex)
    {
        var topology = _topology.Get();
        return ViewTopology<TVertex, TEdge, TEdge>.Adjacent(topology, new(topology.Offsets, topology.Neighbors, topology.EdgeIds), vertex);
    }

    /// <summary>Gets the edges that enter a vertex in the view, in insertion order.</summary>
    /// <param name="vertex">The target vertex.</param>
    /// <returns>Incoming edges; empty when the vertex is not in the view.</returns>
    public IEnumerable<TEdge> InEdges(TVertex vertex)
    {
        var topology = _topology.Get();
        return ViewTopology<TVertex, TEdge, TEdge>.Adjacent(topology, topology.Reverse, vertex);
    }
}
