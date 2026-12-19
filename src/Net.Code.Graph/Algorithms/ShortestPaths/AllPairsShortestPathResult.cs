using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Shortest distances and paths between every ordered pair of vertices.
/// </summary>
/// <remarks>
/// Stored as dense |V| x |V| matrices indexed by vertex id, so lookups cost one hash per vertex argument. For every
/// pair the result keeps the first edge of a shortest path, so a path is rebuilt edge by edge, and parallel edges are
/// told apart. Pairs without a path have no distance.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
/// <typeparam name="TCost">The cost type.</typeparam>
public sealed class AllPairsShortestPathResult<TVertex, TEdge, TCost>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
    where TCost : struct, INumber<TCost>
{
    private readonly Func<TVertex, int> _indexOf;
    private readonly IEqualityComparer<TVertex> _comparer;
    private readonly TVertex[] _vertices;
    private readonly TEdge[] _edges;
    private readonly int[] _targets;
    private readonly IReadOnlyList<TVertex> _vertexView;
    private readonly int _n;
    private readonly TCost[] _distance;
    private readonly bool[] _reachable;
    private readonly int[] _next;
    private IReadOnlyDictionary<TVertex, IReadOnlyDictionary<TVertex, TCost>>? _distances;

    internal AllPairsShortestPathResult(
        Func<TVertex, int> indexOf,
        IEqualityComparer<TVertex> comparer,
        TVertex[] vertices,
        TEdge[] edges,
        int[] targets,
        TCost[] distance,
        bool[] reachable,
        int[] next,
        bool hasNegativeCycle,
        TEdge[] negativeCycle)
    {
        _indexOf = indexOf;
        _comparer = comparer;
        _vertices = vertices;
        _edges = edges;
        _targets = targets;
        _vertexView = ReadOnlyResults.List(vertices);
        _n = vertices.Length;
        _distance = distance;
        _reachable = reachable;
        _next = next;
        HasNegativeCycle = hasNegativeCycle;
        NegativeCycle = ReadOnlyResults.List(negativeCycle);
    }

    /// <summary>Gets the vertices, in insertion order.</summary>
    public IReadOnlyList<TVertex> Vertices => _vertexView;

    /// <summary>Gets a value indicating whether the graph contains a negative cycle (only Floyd-Warshall reports one).</summary>
    public bool HasNegativeCycle { get; }

    /// <summary>
    /// Gets the edges of one negative cycle, in cycle order: each edge's target is the next edge's source, and the last
    /// edge's target is the first edge's source. Empty when <see cref="HasNegativeCycle"/> is <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// This is the witness that the distances are undefined. Floyd-Warshall extracts it only when it detects a negative
    /// cycle, in O(V * E); Johnson's algorithm throws on a negative cycle, so its results always have an empty witness.
    /// </remarks>
    public IReadOnlyList<TEdge> NegativeCycle { get; }

    /// <summary>Gets the distances as nested read-only dictionaries: <c>Distances[source][target]</c>, reachable pairs only.</summary>
    public IReadOnlyDictionary<TVertex, IReadOnlyDictionary<TVertex, TCost>> Distances => _distances ??= BuildDistances();

    /// <summary>Gets the shortest distance from <paramref name="source"/> to <paramref name="target"/>.</summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <returns>The distance, or <see langword="null"/> when there is no path.</returns>
    public TCost? DistanceBetween(TVertex source, TVertex target) =>
        TryGetDistance(source, target, out var distance) ? distance : null;

    /// <summary>Gets the shortest distance from <paramref name="source"/> to <paramref name="target"/>.</summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <param name="distance">The distance, when there is a path.</param>
    /// <returns><see langword="true"/> when there is a path.</returns>
    public bool TryGetDistance(TVertex source, TVertex target, out TCost distance)
    {
        if (TryGetCell(source, target, out var cell))
        {
            distance = _distance[cell];
            return true;
        }

        distance = default;
        return false;
    }

    /// <summary>Gets a shortest path from <paramref name="source"/> to <paramref name="target"/>.</summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <returns>
    /// The path with its vertices, edges and cost, or <see langword="null"/> when there is no path, or when a negative
    /// cycle makes the shortest path undefined.
    /// </returns>
    public GraphPath<TVertex, TEdge, TCost>? PathBetween(TVertex source, TVertex target) =>
        TryGetPath(source, target, out var path) ? path : null;

    /// <summary>Gets a shortest path from <paramref name="source"/> to <paramref name="target"/>.</summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <param name="path">The path with its vertices, edges and cost, when there is one.</param>
    /// <returns><see langword="true"/> when there is a path.</returns>
    public bool TryGetPath(TVertex source, TVertex target, [NotNullWhen(true)] out GraphPath<TVertex, TEdge, TCost>? path)
    {
        path = null;
        if (!TryGetCell(source, target, out var cell))
        {
            return false;
        }

        var s = _indexOf(source);
        var t = _indexOf(target);
        var vertices = new List<TVertex> { _vertices[s] };
        var edges = new List<TEdge>();
        var current = s;
        for (var hop = 0; hop < _n && current != t; hop++)
        {
            var edge = _next[(current * _n) + t];
            if (edge < 0)
            {
                return false;
            }

            edges.Add(_edges[edge]);
            current = _targets[edge];
            vertices.Add(_vertices[current]);
        }

        if (current != t)
        {
            return false;
        }

        path = new GraphPath<TVertex, TEdge, TCost>([.. vertices], [.. edges], _distance[cell]);
        return true;
    }

    /// <summary>
    /// Checks this result against <paramref name="graph"/>: proves the distances optimal, or the negative cycle real.
    /// </summary>
    /// <remarks>
    /// Without a negative cycle, it checks for every source s that d(s, s) is zero, that every edge u -> v with
    /// d(s, u) defined has d(s, v) defined and at most d(s, u) + w (so no path is shorter), and that every reported
    /// distance is the cost of the reported path along edges of the graph (so it is achieved). That takes
    /// O(V * E + V² * L) time, L the length of the longest reported path, and claims <see cref="CertificateClaim.Optimal"/>.
    /// With a negative cycle, it checks that <see cref="NegativeCycle"/> is a closed walk along edges of the graph with
    /// negative total weight and claims <see cref="CertificateClaim.Witnessed"/>.
    /// </remarks>
    /// <param name="graph">The graph to check against.</param>
    /// <param name="weight">Gets the cost of an edge; use the selector the algorithm used.</param>
    /// <param name="tolerance">The relative tolerance for floating-point costs; integer and decimal costs compare exactly.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="weight"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or not finite.</exception>
    public VerificationResult<TVertex, TEdge> Verify(IReadOnlyDirectedGraph<TVertex, TEdge> graph, Func<TEdge, TCost> weight, double tolerance = CostTolerance.Default)
    {
        var checkGraph = CheckGraph<TVertex, TEdge>.Of(graph);
        return HasNegativeCycle
            ? ShortestPathChecker.CheckNegativeCycle(NegativeCycle, checkGraph, weight, tolerance)
            : ShortestPathChecker.CheckAllPairs(this, checkGraph, weight, tolerance);
    }

    private bool TryGetCell(TVertex source, TVertex target, out int cell)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        var s = _indexOf(source);
        var t = _indexOf(target);
        cell = (s * _n) + t;
        return s >= 0 && t >= 0 && _reachable[cell];
    }

    private Dictionary<TVertex, IReadOnlyDictionary<TVertex, TCost>> BuildDistances()
    {
        var outer = new Dictionary<TVertex, IReadOnlyDictionary<TVertex, TCost>>(_n, _comparer);
        for (var s = 0; s < _n; s++)
        {
            outer[_vertices[s]] = new Row(this, s);
        }

        return outer;
    }

    private sealed class Row(AllPairsShortestPathResult<TVertex, TEdge, TCost> owner, int source) : IReadOnlyDictionary<TVertex, TCost>
    {
        public TCost this[TVertex key] =>
            TryGetValue(key, out var value) ? value : throw new KeyNotFoundException($"No path to '{key}'.");

        public IEnumerable<TVertex> Keys => this.Select(pair => pair.Key);

        public IEnumerable<TCost> Values => this.Select(pair => pair.Value);

        public int Count => owner._reachable.AsSpan(source * owner._n, owner._n).Count(true);

        public bool ContainsKey(TVertex key) => TryGetValue(key, out _);

        public bool TryGetValue(TVertex key, out TCost value)
        {
            ArgumentNullException.ThrowIfNull(key);
            var t = owner._indexOf(key);
            if (t >= 0 && owner._reachable[(source * owner._n) + t])
            {
                value = owner._distance[(source * owner._n) + t];
                return true;
            }

            value = default;
            return false;
        }

        public IEnumerator<KeyValuePair<TVertex, TCost>> GetEnumerator()
        {
            for (var t = 0; t < owner._n; t++)
            {
                var cell = (source * owner._n) + t;
                if (owner._reachable[cell])
                {
                    yield return new(owner._vertices[t], owner._distance[cell]);
                }
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

/// <summary>Factory helpers for <see cref="AllPairsShortestPathResult{TVertex, TEdge, TCost}"/>.</summary>
internal static class AllPairsResult
{
    public static AllPairsShortestPathResult<TVertex, TEdge, TCost> Create<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, TCost[] distance, bool[] reachable, int[] next, bool hasNegativeCycle, int[] negativeCycle)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var vertices = topology.Vertices.AsSpan(0, topology.VertexCount).ToArray();
        var edges = topology.Edges.AsSpan(0, topology.EdgeCount).ToArray();
        return new AllPairsShortestPathResult<TVertex, TEdge, TCost>(
            vertex => topology.TryGetId(vertex, out var id) ? id : -1,
            topology.Comparer,
            vertices,
            edges,
            topology.Targets,
            distance,
            reachable,
            next,
            hasNegativeCycle,
            [.. negativeCycle.Select(edge => edges[edge])]);
    }
}
