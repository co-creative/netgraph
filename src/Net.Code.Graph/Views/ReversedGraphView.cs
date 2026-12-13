using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// A read-only view of a directed graph with every edge reversed.
/// </summary>
/// <remarks>
/// The view reads the graph it was made from: later changes to that graph show in the view, and algorithms run on it like on any other graph. Each edge is a <see cref="ReversedEdge{TVertex, TEdge}"/> whose <see cref="ReversedEdge{TVertex, TEdge}.Original"/> is the edge of the graph. The view shares the graph's adjacency index: its out-edges are the graph's in-edges.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type of the underlying graph.</typeparam>
public sealed class ReversedGraphView<TVertex, TEdge> :
    IReadOnlyDirectedGraph<TVertex, ReversedEdge<TVertex, TEdge>>,
    ITopologyProvider<TVertex, ReversedEdge<TVertex, TEdge>>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _source;
    private readonly ViewTopology<TVertex, TEdge, ReversedEdge<TVertex, TEdge>> _topology;

    internal ReversedGraphView(IReadOnlyDirectedGraph<TVertex, TEdge> source)
    {
        _source = source;
        _topology = new(() => Topology<TVertex, TEdge>.Of(source), topology => topology.ToReversed());
    }

    /// <summary>Gets the graph this view reads.</summary>
    public IReadOnlyDirectedGraph<TVertex, TEdge> Graph => _source;

    /// <summary>Gets the comparer that defines vertex identity; the same as the underlying graph's.</summary>
    public IEqualityComparer<TVertex> VertexComparer => _source.VertexComparer;

    /// <summary>Gets the vertices of the view, in the order of the underlying graph.</summary>
    public IReadOnlyList<TVertex> Vertices => ViewTopology<TVertex, TEdge, ReversedEdge<TVertex, TEdge>>.VerticesOf(_topology.Get());

    /// <summary>Gets the edges of the view, in the order of the underlying graph.</summary>
    public IReadOnlyList<ReversedEdge<TVertex, TEdge>> Edges => ViewTopology<TVertex, TEdge, ReversedEdge<TVertex, TEdge>>.EdgesOf(_topology.Get());

    IEnumerable<TVertex> IReadOnlyDirectedGraph<TVertex, ReversedEdge<TVertex, TEdge>>.Vertices => Vertices;

    IEnumerable<ReversedEdge<TVertex, TEdge>> IReadOnlyDirectedGraph<TVertex, ReversedEdge<TVertex, TEdge>>.Edges => Edges;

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

    Topology<TVertex, ReversedEdge<TVertex, TEdge>> ITopologyProvider<TVertex, ReversedEdge<TVertex, TEdge>>.GetTopology() => _topology.Get();

    /// <summary>Gets the edges that leave a vertex in the view, in insertion order.</summary>
    /// <param name="vertex">The source vertex.</param>
    /// <returns>Outgoing edges; empty when the vertex is not in the view.</returns>
    public IEnumerable<ReversedEdge<TVertex, TEdge>> OutEdges(TVertex vertex)
    {
        var topology = _topology.Get();
        return ViewTopology<TVertex, TEdge, ReversedEdge<TVertex, TEdge>>.Adjacent(topology, new(topology.Offsets, topology.Neighbors, topology.EdgeIds), vertex);
    }

    /// <summary>Gets the edges that enter a vertex in the view, in insertion order.</summary>
    /// <param name="vertex">The target vertex.</param>
    /// <returns>Incoming edges; empty when the vertex is not in the view.</returns>
    public IEnumerable<ReversedEdge<TVertex, TEdge>> InEdges(TVertex vertex)
    {
        var topology = _topology.Get();
        return ViewTopology<TVertex, TEdge, ReversedEdge<TVertex, TEdge>>.Adjacent(topology, topology.Reverse, vertex);
    }
}
