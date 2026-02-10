using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Structures;

/// <summary>
/// Mutable directed graph backed by adjacency lists.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class DirectedAdjacencyGraph<TVertex, TEdge> : IMutableDirectedGraph<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly Dictionary<TVertex, List<TEdge>> _adjacency;
    private readonly List<TEdge> _edges = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectedAdjacencyGraph{TVertex, TEdge}"/> class.
    /// </summary>
    /// <param name="vertexComparer">Comparer used for vertex equality.</param>
    public DirectedAdjacencyGraph(IEqualityComparer<TVertex>? vertexComparer = null)
    {
        _adjacency = new Dictionary<TVertex, List<TEdge>>(vertexComparer ?? EqualityComparer<TVertex>.Default);
    }

    /// <inheritdoc />
    public IEnumerable<TVertex> Vertices => _adjacency.Keys;

    /// <inheritdoc />
    public IEnumerable<TEdge> Edges => _edges;

    /// <inheritdoc />
    public int VertexCount => _adjacency.Count;

    /// <inheritdoc />
    public int EdgeCount => _edges.Count;

    /// <inheritdoc />
    public bool ContainsVertex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _adjacency.ContainsKey(vertex);
    }

    /// <inheritdoc />
    public bool AddVertex(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _adjacency.TryAdd(vertex, []);
    }

    /// <inheritdoc />
    public bool AddEdge(TEdge edge)
    {
        ArgumentNullException.ThrowIfNull(edge);

        AddVertex(edge.Source);
        AddVertex(edge.Target);

        _adjacency[edge.Source].Add(edge);
        _edges.Add(edge);
        return true;
    }

    /// <inheritdoc />
    public IEnumerable<TEdge> OutEdges(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _adjacency.TryGetValue(vertex, out var edges) ? edges : [];
    }
}
