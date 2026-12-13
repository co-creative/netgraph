using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// A read-only view of a directed graph as an undirected graph: every edge joins its two endpoints both ways.
/// </summary>
/// <remarks>
/// The view reads the graph it was made from: later changes to that graph show in the view, and algorithms run on it like on any other graph. Edges keep their objects and their <c>Source</c> and <c>Target</c>; a pair of opposite edges stays two parallel edges. The view shares the graph's both-ways adjacency index.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type of the underlying graph.</typeparam>
public sealed class UndirectedGraphView<TVertex, TEdge> :
    IReadOnlyUndirectedGraph<TVertex, TEdge>,
    ITopologyProvider<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _source;
    private readonly ViewTopology<TVertex, TEdge, TEdge> _topology;

    internal UndirectedGraphView(IReadOnlyDirectedGraph<TVertex, TEdge> source)
    {
        _source = source;
        _topology = new(() => Topology<TVertex, TEdge>.Of(source), topology => topology.ToUndirected());
    }

    /// <summary>Gets the graph this view reads.</summary>
    public IReadOnlyDirectedGraph<TVertex, TEdge> Graph => _source;

    /// <summary>Gets the comparer that defines vertex identity; the same as the underlying graph's.</summary>
    public IEqualityComparer<TVertex> VertexComparer => _source.VertexComparer;

    /// <summary>Gets the vertices of the view, in the order of the underlying graph.</summary>
    public IReadOnlyList<TVertex> Vertices => ViewTopology<TVertex, TEdge, TEdge>.VerticesOf(_topology.Get());

    /// <summary>Gets the edges of the view, in the order of the underlying graph.</summary>
    public IReadOnlyList<TEdge> Edges => ViewTopology<TVertex, TEdge, TEdge>.EdgesOf(_topology.Get());

    IEnumerable<TVertex> IReadOnlyUndirectedGraph<TVertex, TEdge>.Vertices => Vertices;

    IEnumerable<TEdge> IReadOnlyUndirectedGraph<TVertex, TEdge>.Edges => Edges;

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

    /// <summary>Gets the edges that touch a vertex in the view, in insertion order; a self-loop is listed once.</summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Adjacent edges; empty when the vertex is not in the view.</returns>
    public IEnumerable<TEdge> AdjacentEdges(TVertex vertex)
    {
        var topology = _topology.Get();
        return ViewTopology<TVertex, TEdge, TEdge>.Adjacent(topology, new(topology.Offsets, topology.Neighbors, topology.EdgeIds), vertex);
    }
}
