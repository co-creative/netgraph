using System.Globalization;
using System.Text.Json.Serialization;
using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.Tool.Catalog;

/// <summary>
/// The facts about a graph that decide which algorithm answers a question: direction, size, weights, cycles, two sides,
/// a distance estimate and density. Each fact is computed in O(V + E) the first time a rule asks for it, and
/// <see cref="Measured"/> reports only the facts that were asked for.
/// </summary>
/// <param name="graph">The graph.</param>
/// <param name="weightKey">The edge attribute that holds each edge's weight.</param>
/// <param name="heuristicKey">The vertex attribute that holds the distance estimate, or <see langword="null"/> when none was named.</param>
internal sealed class GraphFacts(GraphDocument graph, string weightKey = GraphDocument.WeightAttribute, string? heuristicKey = null)
{
    private readonly GraphDocument _graph = graph ?? throw new ArgumentNullException(nameof(graph));
    private bool? _weighted;
    private bool? _hasNegativeWeights;
    private bool? _isAcyclic;
    private bool? _isBipartite;
    private bool? _hasHeuristic;
    private double? _density;

    /// <summary>The edge attribute that holds each edge's weight.</summary>
    public string WeightKey { get; } = weightKey ?? throw new ArgumentNullException(nameof(weightKey));

    /// <summary>The vertex attribute that holds the distance estimate, or <see langword="null"/>.</summary>
    public string? HeuristicKey { get; } = heuristicKey;

    /// <summary>Whether the graph is directed.</summary>
    public bool Directed => _graph.IsDirected;

    /// <summary>The number of vertices.</summary>
    public int VertexCount => _graph.VertexCount;

    /// <summary>The number of edges.</summary>
    public int EdgeCount => _graph.EdgeCount;

    /// <summary>Whether every edge has a finite number for <see cref="WeightKey"/>.</summary>
    public bool Weighted => _weighted ??= _graph.Edges.All(edge => edge.TryGetNumber(WeightKey, out _));

    /// <summary>Whether an edge has a negative number for <see cref="WeightKey"/>.</summary>
    public bool HasNegativeWeights =>
        _hasNegativeWeights ??= _graph.Edges.Any(edge => edge.TryGetNumber(WeightKey, out var weight) && weight < 0);

    /// <summary>
    /// Whether the graph has no cycle: along the edge directions for a directed graph, and no closed walk without a
    /// repeated edge for an undirected one. A self-loop is a cycle.
    /// </summary>
    public bool IsAcyclic => _isAcyclic ??= Directed ? IsDirectedAcyclic() : IsForest();

    /// <summary>Whether the vertices split into two sides with every edge between them, ignoring the edge directions.</summary>
    public bool IsBipartite => _isBipartite ??= HasTwoSides();

    /// <summary>Whether <see cref="HeuristicKey"/> was named and every vertex has a finite number for it.</summary>
    public bool HasHeuristic => _hasHeuristic ??= HeuristicKey is not null && _graph.Vertices.All(vertex =>
        _graph.VertexAttributes.TryGetValue(vertex, out var attributes) &&
        attributes.TryGetValue(HeuristicKey, out var raw) &&
        double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
        double.IsFinite(value));

    /// <summary>
    /// The edges divided by the pairs of vertices the graph can join: V·(V − 1) ordered pairs for a directed graph and
    /// half as many for an undirected one; 0 for fewer than two vertices.
    /// </summary>
    public double Density => _density ??= VertexCount < 2
        ? 0d
        : EdgeCount / (VertexCount * (VertexCount - 1d) / (Directed ? 1d : 2d));

    /// <summary>The facts measured so far; the ones no rule asked for are <see langword="null"/>.</summary>
    public MeasuredFacts Measured => new()
    {
        Directed = Directed,
        VertexCount = VertexCount,
        EdgeCount = EdgeCount,
        Weighted = _weighted,
        HasNegativeWeights = _hasNegativeWeights,
        IsAcyclic = _isAcyclic,
        IsBipartite = _isBipartite,
        HasHeuristic = _hasHeuristic,
        Density = _density,
    };

    /// <summary>Kahn's algorithm: the graph is acyclic when every vertex can be removed after its predecessors.</summary>
    private bool IsDirectedAcyclic()
    {
        var inDegree = _graph.Vertices.ToDictionary(vertex => vertex, _ => 0, StringComparer.Ordinal);
        var successors = _graph.Vertices.ToDictionary(vertex => vertex, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var edge in _graph.Edges)
        {
            successors[edge.Source].Add(edge.Target);
            inDegree[edge.Target]++;
        }

        var ready = new Queue<string>(inDegree.Where(pair => pair.Value == 0).Select(pair => pair.Key));
        var removed = 0;
        while (ready.TryDequeue(out var vertex))
        {
            removed++;
            foreach (var successor in successors[vertex])
            {
                if (--inDegree[successor] == 0)
                {
                    ready.Enqueue(successor);
                }
            }
        }

        return removed == VertexCount;
    }

    /// <summary>An undirected graph is a forest when no edge joins two vertices that are already connected.</summary>
    private bool IsForest()
    {
        var parent = _graph.Vertices.ToDictionary(vertex => vertex, vertex => vertex, StringComparer.Ordinal);
        foreach (var edge in _graph.Edges)
        {
            var source = Root(edge.Source);
            var target = Root(edge.Target);
            if (source == target)
            {
                return false;
            }

            parent[source] = target;
        }

        return true;

        string Root(string vertex)
        {
            while (parent[vertex] != vertex)
            {
                parent[vertex] = parent[parent[vertex]];
                vertex = parent[vertex];
            }

            return vertex;
        }
    }

    /// <summary>Two-colors every connected part by breadth-first search; an edge between two vertices of one color fails it.</summary>
    private bool HasTwoSides()
    {
        var neighbors = _graph.Vertices.ToDictionary(vertex => vertex, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var edge in _graph.Edges)
        {
            neighbors[edge.Source].Add(edge.Target);
            neighbors[edge.Target].Add(edge.Source);
        }

        var side = new Dictionary<string, bool>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        foreach (var start in _graph.Vertices)
        {
            if (!side.TryAdd(start, false))
            {
                continue;
            }

            queue.Enqueue(start);
            while (queue.TryDequeue(out var vertex))
            {
                foreach (var neighbor in neighbors[vertex])
                {
                    if (side.TryAdd(neighbor, !side[vertex]))
                    {
                        queue.Enqueue(neighbor);
                    }
                    else if (side[neighbor] == side[vertex])
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }
}

/// <summary>
/// The facts <see cref="GraphFacts"/> measured: direction and size always, the others only when a rule asked for them.
/// A fact that was not measured is <see langword="null"/> and is not written.
/// </summary>
internal sealed record MeasuredFacts
{
    /// <summary>Whether the graph is directed.</summary>
    public required bool Directed { get; init; }

    /// <summary>The number of vertices.</summary>
    public required int VertexCount { get; init; }

    /// <summary>The number of edges.</summary>
    public required int EdgeCount { get; init; }

    /// <summary>Whether every edge has a number for the weight attribute.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Weighted { get; init; }

    /// <summary>Whether an edge weight is negative.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? HasNegativeWeights { get; init; }

    /// <summary>Whether the graph has no cycle.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsAcyclic { get; init; }

    /// <summary>Whether the graph has two sides with every edge between them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsBipartite { get; init; }

    /// <summary>Whether every vertex has a number for the distance estimate.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? HasHeuristic { get; init; }

    /// <summary>The share of the possible edges that the graph has.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Density { get; init; }
}
