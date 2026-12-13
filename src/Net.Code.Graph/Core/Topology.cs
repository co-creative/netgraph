using System.Runtime.CompilerServices;

namespace Net.Code.Graph.Core;

/// <summary>
/// Implemented by graphs that can hand algorithms a cached <see cref="Topology{TVertex, TEdge}"/>.
/// </summary>
internal interface ITopologyProvider<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    Topology<TVertex, TEdge> GetTopology();
}

/// <summary>
/// Immutable compressed-sparse-row (CSR) view of a graph over dense vertex and edge ids.
/// </summary>
/// <remarks>
/// The adjacency of vertex <c>v</c> is <c>Neighbors[Offsets[v]..Offsets[v + 1]]</c>, with the matching edge ids
/// in <see cref="EdgeIds"/>, in edge insertion order. For a directed graph that is the out-adjacency; for an
/// undirected graph every edge appears at both endpoints (a self-loop once). Algorithms translate
/// <typeparamref name="TVertex"/> to an id once at the boundary and then work on plain arrays.
/// </remarks>
internal sealed class Topology<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly Dictionary<TVertex, int> _ids;
    private ReverseAdjacency? _reverse;
    private ReverseAdjacency? _bothWays;

    private Topology(
        Dictionary<TVertex, int> ids,
        TVertex[] vertices,
        int vertexCount,
        TEdge[] edges,
        int[] sources,
        int[] targets,
        int edgeCount,
        bool undirected,
        int version)
    {
        _ids = ids;
        Vertices = vertices;
        VertexCount = vertexCount;
        Edges = edges;
        Sources = sources;
        Targets = targets;
        EdgeCount = edgeCount;
        IsUndirected = undirected;
        Version = version;
        (Offsets, Neighbors, EdgeIds) = BuildAdjacency(vertexCount, sources, targets, edgeCount, undirected, reverse: false);
    }

    /// <summary>Creates a topology over adjacency arrays that already exist, for views that share another topology's index.</summary>
    private Topology(
        Dictionary<TVertex, int> ids,
        TVertex[] vertices,
        int vertexCount,
        TEdge[] edges,
        int[] sources,
        int[] targets,
        int edgeCount,
        bool undirected,
        int version,
        ReverseAdjacency forward,
        ReverseAdjacency? reverse)
    {
        _ids = ids;
        Vertices = vertices;
        VertexCount = vertexCount;
        Edges = edges;
        Sources = sources;
        Targets = targets;
        EdgeCount = edgeCount;
        IsUndirected = undirected;
        Version = version;
        (Offsets, Neighbors, EdgeIds) = (forward.Offsets, forward.Neighbors, forward.EdgeIds);
        _reverse = reverse;
    }

    public int Version { get; }

    public bool IsUndirected { get; }

    public int VertexCount { get; }

    public int EdgeCount { get; }

    /// <summary>Vertex by id; only the first <see cref="VertexCount"/> entries are valid.</summary>
    public TVertex[] Vertices { get; }

    /// <summary>Edge by id; only the first <see cref="EdgeCount"/> entries are valid.</summary>
    public TEdge[] Edges { get; }

    /// <summary>Source vertex id by edge id.</summary>
    public int[] Sources { get; }

    /// <summary>Target vertex id by edge id.</summary>
    public int[] Targets { get; }

    public int[] Offsets { get; }

    public int[] Neighbors { get; }

    public int[] EdgeIds { get; }

    public IEqualityComparer<TVertex> Comparer => _ids.Comparer;

    /// <summary>In-adjacency of a directed graph (built on first use): predecessors in edge insertion order.</summary>
    public ReverseAdjacency Reverse
    {
        get
        {
            var reverse = Volatile.Read(ref _reverse);
            if (reverse is null)
            {
                var (offsets, neighbors, edgeIds) = BuildAdjacency(VertexCount, Sources, Targets, EdgeCount, IsUndirected, reverse: true);
                reverse = new ReverseAdjacency(offsets, neighbors, edgeIds);
                Volatile.Write(ref _reverse, reverse);
            }

            return reverse;
        }
    }

    /// <summary>
    /// Adjacency with every edge at both endpoints (a self-loop once), in edge insertion order; built on first use.
    /// For an undirected graph this is the forward adjacency itself.
    /// </summary>
    public ReverseAdjacency BothWays
    {
        get
        {
            if (IsUndirected)
            {
                return new ReverseAdjacency(Offsets, Neighbors, EdgeIds);
            }

            var bothWays = Volatile.Read(ref _bothWays);
            if (bothWays is null)
            {
                var (offsets, neighbors, edgeIds) = BuildAdjacency(VertexCount, Sources, Targets, EdgeCount, undirected: true, reverse: false);
                bothWays = new ReverseAdjacency(offsets, neighbors, edgeIds);
                Volatile.Write(ref _bothWays, bothWays);
            }

            return bothWays;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetId(TVertex vertex, out int id) => _ids.TryGetValue(vertex, out id) && id < VertexCount;

    /// <summary>Returns the id of a vertex that must exist, or throws <see cref="ArgumentException"/>.</summary>
    public int GetRequiredId(TVertex vertex, string parameterName, string role = "vertex")
    {
        ArgumentNullException.ThrowIfNull(vertex, parameterName);
        if (!TryGetId(vertex, out var id))
        {
            throw new ArgumentException($"The {role} must exist in the graph.", parameterName);
        }

        return id;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Degree(int vertex) => Offsets[vertex + 1] - Offsets[vertex];

    /// <summary>The other endpoint of edge <paramref name="edgeId"/> seen from <paramref name="vertex"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Opposite(int edgeId, int vertex) => Sources[edgeId] == vertex ? Targets[edgeId] : Sources[edgeId];

    internal static Topology<TVertex, TEdge> FromStore(
        Dictionary<TVertex, int> ids,
        TVertex[] vertices,
        int vertexCount,
        TEdge[] edges,
        int[] sources,
        int[] targets,
        int edgeCount,
        bool undirected,
        int version) =>
        new(ids, vertices, vertexCount, edges, sources, targets, edgeCount, undirected, version);

    /// <summary>Gets the cached topology of a library graph, or builds one for any other implementation.</summary>
    public static Topology<TVertex, TEdge> Of(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (graph is ITopologyProvider<TVertex, TEdge> provider)
        {
            return provider.GetTopology();
        }

        // Foreign implementation: walk vertices and their out-edges so per-vertex edge order is preserved.
        var builder = new Builder(graph.VertexComparer);
        foreach (var vertex in graph.Vertices)
        {
            builder.Vertex(vertex);
        }

        for (var i = 0; i < builder.VertexCount; i++)
        {
            foreach (var edge in graph.OutEdges(builder.VertexAt(i)))
            {
                builder.Edge(edge);
            }
        }

        return builder.Build(undirected: false);
    }

    /// <summary>Gets the cached topology of a library graph, or builds one for any other implementation.</summary>
    public static Topology<TVertex, TEdge> Of(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (graph is ITopologyProvider<TVertex, TEdge> provider)
        {
            return provider.GetTopology();
        }

        var builder = new Builder(graph.VertexComparer);
        foreach (var vertex in graph.Vertices)
        {
            builder.Vertex(vertex);
        }

        foreach (var edge in graph.Edges)
        {
            builder.Edge(edge);
        }

        return builder.Build(undirected: true);
    }

    /// <summary>
    /// The same graph with every edge reversed. Shares the id map, the vertices and both adjacency indexes: the
    /// in-adjacency of this topology becomes the out-adjacency of the result, and the other way round. Only the
    /// array of wrapped edges is new.
    /// </summary>
    public Topology<TVertex, ReversedEdge<TVertex, TEdge>> ToReversed()
    {
        var reversed = new ReversedEdge<TVertex, TEdge>[EdgeCount];
        for (var e = 0; e < reversed.Length; e++)
        {
            reversed[e] = new ReversedEdge<TVertex, TEdge>(Edges[e]);
        }

        var inward = Reverse;
        return new Topology<TVertex, ReversedEdge<TVertex, TEdge>>(
            _ids, Vertices, VertexCount, reversed, Targets, Sources, EdgeCount, undirected: false, Version,
            forward: new(inward.Offsets, inward.Neighbors, inward.EdgeIds),
            reverse: new(Offsets, Neighbors, EdgeIds));
    }

    /// <summary>
    /// This directed graph read as undirected: every edge is adjacent to both of its endpoints. Shares the id map,
    /// the vertices, the edges and the both-ways adjacency index.
    /// </summary>
    public Topology<TVertex, TEdge> ToUndirected() =>
        IsUndirected
            ? this
            : new Topology<TVertex, TEdge>(
                _ids, Vertices, VertexCount, Edges, Sources, Targets, EdgeCount, undirected: true, Version,
                forward: BothWays,
                reverse: null);

    /// <summary>
    /// The subgraph of the vertices and edges that are kept: an edge stays when it is kept and both of its endpoints
    /// are. Vertices and edges keep their relative order; the vertex and edge objects are not copied.
    /// </summary>
    public Topology<TVertex, TEdge> Filter(Predicate<TVertex>? keepVertex, Predicate<TEdge>? keepEdge)
    {
        var newId = new int[VertexCount];
        var ids = new Dictionary<TVertex, int>(Comparer);
        var vertices = new List<TVertex>();
        for (var v = 0; v < VertexCount; v++)
        {
            if (keepVertex is null || keepVertex(Vertices[v]))
            {
                newId[v] = vertices.Count;
                ids.Add(Vertices[v], vertices.Count);
                vertices.Add(Vertices[v]);
            }
            else
            {
                newId[v] = -1;
            }
        }

        var edges = new List<TEdge>();
        var sources = new List<int>();
        var targets = new List<int>();
        for (var e = 0; e < EdgeCount; e++)
        {
            var source = newId[Sources[e]];
            var target = newId[Targets[e]];
            if (source >= 0 && target >= 0 && (keepEdge is null || keepEdge(Edges[e])))
            {
                edges.Add(Edges[e]);
                sources.Add(source);
                targets.Add(target);
            }
        }

        return new Topology<TVertex, TEdge>(
            ids, [.. vertices], vertices.Count, [.. edges], [.. sources], [.. targets], edges.Count, IsUndirected, Version);
    }

    private static (int[] Offsets, int[] Neighbors, int[] EdgeIds) BuildAdjacency(
        int vertexCount, int[] sources, int[] targets, int edgeCount, bool undirected, bool reverse)
    {
        var from = reverse ? targets : sources;
        var to = reverse ? sources : targets;

        var offsets = new int[vertexCount + 1];
        for (var e = 0; e < edgeCount; e++)
        {
            offsets[from[e] + 1]++;
            if (undirected && from[e] != to[e])
            {
                offsets[to[e] + 1]++;
            }
        }

        for (var v = 0; v < vertexCount; v++)
        {
            offsets[v + 1] += offsets[v];
        }

        var slots = offsets[vertexCount];
        var neighbors = new int[slots];
        var edgeIds = new int[slots];
        var fill = offsets.AsSpan(0, vertexCount).ToArray();
        for (var e = 0; e < edgeCount; e++)
        {
            var a = from[e];
            var b = to[e];
            var slot = fill[a]++;
            neighbors[slot] = b;
            edgeIds[slot] = e;
            if (undirected && a != b)
            {
                slot = fill[b]++;
                neighbors[slot] = a;
                edgeIds[slot] = e;
            }
        }

        return (offsets, neighbors, edgeIds);
    }

    /// <summary>Adjacency arrays with the same layout as the forward adjacency.</summary>
    internal sealed record ReverseAdjacency(int[] Offsets, int[] Neighbors, int[] EdgeIds);

    private sealed class Builder(IEqualityComparer<TVertex> comparer)
    {
        private readonly Dictionary<TVertex, int> _ids = new(comparer);
        private readonly List<TVertex> _vertices = [];
        private readonly List<TEdge> _edges = [];
        private readonly List<int> _sources = [];
        private readonly List<int> _targets = [];

        public int VertexCount => _vertices.Count;

        public TVertex VertexAt(int id) => _vertices[id];

        public int Vertex(TVertex vertex)
        {
            if (!_ids.TryGetValue(vertex, out var id))
            {
                id = _vertices.Count;
                _ids.Add(vertex, id);
                _vertices.Add(vertex);
            }

            return id;
        }

        public void Edge(TEdge edge)
        {
            _sources.Add(Vertex(edge.Source));
            _targets.Add(Vertex(edge.Target));
            _edges.Add(edge);
        }

        public Topology<TVertex, TEdge> Build(bool undirected) =>
            new(_ids, [.. _vertices], _vertices.Count, [.. _edges], [.. _sources], [.. _targets], _edges.Count, undirected, version: 0);
    }
}
