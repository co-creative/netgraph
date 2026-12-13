using System.Collections;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.Structures;

/// <summary>
/// Mutable directed graph. Parallel edges and self-loops are allowed; edges keep their insertion order.
/// </summary>
/// <remarks>
/// Vertices and edges are stored in flat, id-indexed arrays. Algorithms run on a compressed adjacency snapshot
/// that the graph builds on first use and caches until the next mutation, so repeated queries on an unchanged
/// graph pay for it once. Concurrent reads (including running algorithms) are safe while nobody mutates the graph.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class DirectedAdjacencyGraph<TVertex, TEdge> :
    IMutableDirectedGraph<TVertex, TEdge>,
    IEnumerable<TEdge>,
    ITopologyProvider<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly GraphStore<TVertex, TEdge> _store;

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectedAdjacencyGraph{TVertex, TEdge}"/> class.
    /// </summary>
    /// <param name="vertexComparer">Comparer that defines vertex identity; defaults to <see cref="EqualityComparer{T}.Default"/>.</param>
    public DirectedAdjacencyGraph(IEqualityComparer<TVertex>? vertexComparer = null)
    {
        _store = new GraphStore<TVertex, TEdge>(undirected: false, vertexComparer);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectedAdjacencyGraph{TVertex, TEdge}"/> class with room for
    /// the given number of vertices and edges.
    /// </summary>
    /// <param name="vertexCapacity">Number of vertices to reserve room for.</param>
    /// <param name="edgeCapacity">Number of edges to reserve room for.</param>
    /// <param name="vertexComparer">Comparer that defines vertex identity; defaults to <see cref="EqualityComparer{T}.Default"/>.</param>
    public DirectedAdjacencyGraph(int vertexCapacity, int edgeCapacity, IEqualityComparer<TVertex>? vertexComparer = null)
    {
        _store = new GraphStore<TVertex, TEdge>(undirected: false, vertexComparer, vertexCapacity, edgeCapacity);
    }

    /// <inheritdoc />
    public IEqualityComparer<TVertex> VertexComparer => _store.Comparer;

    /// <summary>
    /// Gets all vertices in insertion order.
    /// </summary>
    public IReadOnlyList<TVertex> Vertices => _store.Vertices;

    /// <summary>
    /// Gets all edges in insertion order.
    /// </summary>
    public IReadOnlyList<TEdge> Edges => _store.Edges;

    IEnumerable<TVertex> IReadOnlyDirectedGraph<TVertex, TEdge>.Vertices => _store.Vertices;

    IEnumerable<TEdge> IReadOnlyDirectedGraph<TVertex, TEdge>.Edges => _store.Edges;

    /// <inheritdoc />
    public int VertexCount => _store.VertexCount;

    /// <inheritdoc />
    public int EdgeCount => _store.EdgeCount;

    /// <inheritdoc />
    public bool ContainsVertex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _store.ContainsVertex(vertex);
    }

    /// <inheritdoc />
    public bool AddVertex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        _store.AddVertex(vertex, out var added);
        return added;
    }

    /// <summary>
    /// Adds every vertex in <paramref name="vertices"/> that is not yet in the graph.
    /// </summary>
    /// <param name="vertices">The vertices to add.</param>
    public void AddVertices(IEnumerable<TVertex> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        if (vertices.TryGetNonEnumeratedCount(out var count))
        {
            _store.EnsureCapacity(VertexCount + count, 0);
        }

        foreach (var vertex in vertices)
        {
            AddVertex(vertex);
        }
    }

    /// <summary>
    /// Adds an edge, adding its endpoints first when they are new. Parallel edges are kept.
    /// </summary>
    /// <param name="edge">The edge to add.</param>
    /// <returns>Always <see langword="true"/>: every edge is added.</returns>
    public bool AddEdge(TEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(edge.Source, nameof(edge));
        ArgumentNullException.ThrowIfNull(edge.Target, nameof(edge));
        _store.AddEdge(edge);
        return true;
    }

    /// <summary>
    /// Adds every edge in <paramref name="edges"/>, in order.
    /// </summary>
    /// <param name="edges">The edges to add.</param>
    public void AddEdges(IEnumerable<TEdge> edges)
    {
        ArgumentNullException.ThrowIfNull(edges);
        if (edges.TryGetNonEnumeratedCount(out var count))
        {
            _store.EnsureCapacity(0, EdgeCount + count);
        }

        foreach (var edge in edges)
        {
            AddEdge(edge);
        }
    }

    /// <summary>
    /// Removes a vertex and every edge that touches it.
    /// </summary>
    /// <param name="vertex">The vertex to remove.</param>
    /// <returns><see langword="true"/> when the vertex was found and removed; otherwise <see langword="false"/>.</returns>
    /// <remarks>
    /// The cost is a scan of all edges: the incoming-edge index is rebuilt after every change, so it would not be cheaper. The remaining vertices and edges keep their order. Lists and algorithm results obtained
    /// before the removal are not affected by it.
    /// </remarks>
    public bool RemoveVertex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _store.RemoveVertex(vertex);
    }

    /// <summary>
    /// Removes the first edge, in insertion order, that equals <paramref name="edge"/>.
    /// </summary>
    /// <param name="edge">The edge to remove; it is compared with the edge type's own equality.</param>
    /// <returns><see langword="true"/> when a matching edge was found and removed; otherwise <see langword="false"/>.</returns>
    /// <remarks>
    /// Only the edges at <c>edge.Source</c> are searched, so the cost is proportional to that vertex's degree.
    /// The endpoints stay in the graph.
    /// </remarks>
    public bool RemoveEdge(TEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);
        ArgumentNullException.ThrowIfNull(edge.Source, nameof(edge));
        return _store.RemoveEdge(edge);
    }

    /// <summary>
    /// Removes every vertex that matches a predicate, together with the edges that touch them.
    /// </summary>
    /// <param name="match">The condition a vertex must meet to be removed.</param>
    /// <returns>The number of vertices removed.</returns>
    /// <remarks>One pass over the vertices and one over the edges, however many vertices are removed.</remarks>
    public int RemoveVertexWhere(Predicate<TVertex> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        return _store.RemoveVertexWhere(match);
    }

    /// <summary>
    /// Removes every edge that matches a predicate.
    /// </summary>
    /// <param name="match">The condition an edge must meet to be removed.</param>
    /// <returns>The number of edges removed.</returns>
    /// <remarks>One pass over the edges; the endpoints stay in the graph.</remarks>
    public int RemoveEdgeWhere(Predicate<TEdge> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        return _store.RemoveEdgeWhere(match);
    }

    /// <summary>
    /// Adds an edge to the graph. Enables collection initializer syntax.
    /// </summary>
    /// <param name="edge">The edge to add.</param>
    public void Add(TEdge edge) => AddEdge(edge);

    /// <summary>
    /// Reserves room for at least the given total number of vertices and edges.
    /// </summary>
    /// <param name="vertexCapacity">Total number of vertices.</param>
    /// <param name="edgeCapacity">Total number of edges.</param>
    public void EnsureCapacity(int vertexCapacity, int edgeCapacity) => _store.EnsureCapacity(vertexCapacity, edgeCapacity);

    /// <inheritdoc />
    public IEnumerable<TEdge> OutEdges(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _store.EdgesAt(vertex);
    }

    /// <summary>
    /// Gets all incoming edges for a vertex, in insertion order.
    /// </summary>
    /// <param name="vertex">The target vertex.</param>
    /// <returns>
    /// Incoming edges, as the graph was when the method was called. If the vertex is unknown, an empty sequence is returned.
    /// </returns>
    /// <remarks>
    /// Incoming edges come from an index that is built on the first call after a change, in O(V + E), and shared with
    /// the algorithms; after that each call costs the vertex's in-degree.
    /// </remarks>
    public IEnumerable<TEdge> InEdges(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        var topology = _store.GetTopology();
        if (!topology.TryGetId(vertex, out var id))
        {
            return [];
        }

        var reverse = topology.Reverse;
        return EdgesBetween(topology.Edges, reverse.EdgeIds, reverse.Offsets[id], reverse.Offsets[id + 1]);
    }

    /// <inheritdoc />
    public IEnumerator<TEdge> GetEnumerator() => _store.Edges.GetEnumerator();

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    Topology<TVertex, TEdge> ITopologyProvider<TVertex, TEdge>.GetTopology() => _store.GetTopology();

    private static IEnumerable<TEdge> EdgesBetween(TEdge[] edges, int[] edgeIds, int start, int end)
    {
        for (var slot = start; slot < end; slot++)
        {
            yield return edges[edgeIds[slot]];
        }
    }
}
