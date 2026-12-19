namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>
/// The caller's graph as the checkers see it: vertices numbered in enumeration order, edges in enumeration order with
/// their endpoint numbers, and adjacency built on demand. It is built from the public graph interfaces only, so a
/// checker shares no code with the algorithm cores it checks. Building it costs O(V + E).
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
internal sealed class CheckGraph<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private const string GraphParameter = "graph";

    private readonly Dictionary<TVertex, int> _ids;
    private Adjacency? _out;
    private Adjacency? _in;
    private HashSet<TEdge>? _edgeSet;

    private CheckGraph(IEqualityComparer<TVertex> comparer, IEnumerable<TVertex> vertices, IEnumerable<TEdge> edges, bool isUndirected)
    {
        Comparer = comparer;
        IsUndirected = isUndirected;
        _ids = new Dictionary<TVertex, int>(comparer);
        var vertexList = new List<TVertex>();
        foreach (var vertex in vertices)
        {
            if (_ids.TryAdd(vertex, vertexList.Count))
            {
                vertexList.Add(vertex);
            }
        }

        Vertices = [.. vertexList];
        Edges = [.. edges];
        Sources = new int[Edges.Length];
        Targets = new int[Edges.Length];
        for (var e = 0; e < Edges.Length; e++)
        {
            Sources[e] = IdOfEndpoint(Edges[e].Source);
            Targets[e] = IdOfEndpoint(Edges[e].Target);
        }
    }

    /// <summary>Gets the comparer the graph uses for vertices.</summary>
    public IEqualityComparer<TVertex> Comparer { get; }

    /// <summary>Gets a value indicating whether edges can be traversed both ways.</summary>
    public bool IsUndirected { get; }

    /// <summary>Gets the vertices, by id.</summary>
    public TVertex[] Vertices { get; }

    /// <summary>Gets the edges, by id.</summary>
    public TEdge[] Edges { get; }

    /// <summary>Gets the source vertex id of every edge.</summary>
    public int[] Sources { get; }

    /// <summary>Gets the target vertex id of every edge.</summary>
    public int[] Targets { get; }

    /// <summary>Gets the number of vertices.</summary>
    public int VertexCount => Vertices.Length;

    /// <summary>Gets the number of edges.</summary>
    public int EdgeCount => Edges.Length;

    /// <summary>Gets the edges leaving every vertex (both directions for an undirected graph), in edge order.</summary>
    public Adjacency Out => _out ??= BuildAdjacency(reverse: false);

    /// <summary>Gets the edges entering every vertex (both directions for an undirected graph), in edge order.</summary>
    public Adjacency In => _in ??= IsUndirected ? Out : BuildAdjacency(reverse: true);

    /// <summary>Wraps a directed graph.</summary>
    public static CheckGraph<TVertex, TEdge> Of(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        ArgumentNullException.ThrowIfNull(graph, GraphParameter);
        return new(graph.VertexComparer, graph.Vertices, graph.Edges, isUndirected: false);
    }

    /// <summary>Wraps an undirected graph.</summary>
    public static CheckGraph<TVertex, TEdge> Of(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        ArgumentNullException.ThrowIfNull(graph, GraphParameter);
        return new(graph.VertexComparer, graph.Vertices, graph.Edges, isUndirected: true);
    }

    /// <summary>Gets the id of <paramref name="vertex"/>.</summary>
    public bool TryGetId(TVertex vertex, out int id) => _ids.TryGetValue(vertex, out id);

    /// <summary>Gets the id of a vertex that the result names.</summary>
    /// <exception cref="ArgumentException">The graph does not contain the vertex.</exception>
    public int RequireId(TVertex vertex) =>
        _ids.TryGetValue(vertex, out var id)
            ? id
            : throw new ArgumentException($"The graph does not contain the result's vertex '{vertex}'.", GraphParameter);

    /// <summary>Determines whether the graph contains an edge equal to <paramref name="edge"/>.</summary>
    public bool ContainsEdge(TEdge edge) => (_edgeSet ??= [.. Edges]).Contains(edge);

    /// <summary>Gets the vertex at the other end of edge <paramref name="edge"/> from <paramref name="vertex"/>.</summary>
    public int Opposite(int edge, int vertex) => Sources[edge] == vertex ? Targets[edge] : Sources[edge];

    private int IdOfEndpoint(TVertex vertex) =>
        _ids.TryGetValue(vertex, out var id)
            ? id
            : throw new ArgumentException($"An edge of the graph ends at '{vertex}', which is not a vertex of the graph.", GraphParameter);

    private Adjacency BuildAdjacency(bool reverse)
    {
        var n = VertexCount;
        var offsets = new int[n + 1];
        for (var e = 0; e < EdgeCount; e++)
        {
            offsets[(reverse ? Targets[e] : Sources[e]) + 1]++;
            if (IsUndirected && Sources[e] != Targets[e])
            {
                offsets[Targets[e] + 1]++;
            }
        }

        for (var v = 0; v < n; v++)
        {
            offsets[v + 1] += offsets[v];
        }

        var neighbors = new int[offsets[n]];
        var edgeIds = new int[offsets[n]];
        var fill = offsets[..n];
        for (var e = 0; e < EdgeCount; e++)
        {
            var (from, to) = reverse ? (Targets[e], Sources[e]) : (Sources[e], Targets[e]);
            Add(from, to, e);
            if (IsUndirected && from != to)
            {
                Add(to, from, e);
            }
        }

        return new Adjacency(offsets, neighbors, edgeIds);

        void Add(int from, int to, int edge)
        {
            var slot = fill[from]++;
            neighbors[slot] = to;
            edgeIds[slot] = edge;
        }
    }

    /// <summary>Compressed adjacency: the slots of vertex v are <c>Offsets[v]</c> up to <c>Offsets[v + 1]</c>.</summary>
    internal sealed record Adjacency(int[] Offsets, int[] Neighbors, int[] EdgeIds);
}
