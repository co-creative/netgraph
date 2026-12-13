using System.Collections;
using System.Numerics;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Shortest distances and paths between every ordered pair of vertices.
/// </summary>
/// <remarks>
/// Stored as dense |V| x |V| matrices indexed by vertex id, so lookups cost one hash per vertex argument.
/// Pairs without a path have no distance.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TCost">The cost type.</typeparam>
public sealed class AllPairsShortestPathResult<TVertex, TCost>
    where TVertex : notnull
    where TCost : struct, INumber<TCost>
{
    private readonly Func<TVertex, int> _indexOf;
    private readonly IEqualityComparer<TVertex> _comparer;
    private readonly TVertex[] _vertices;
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
        TCost[] distance,
        bool[] reachable,
        int[] next,
        bool hasNegativeCycle)
    {
        _indexOf = indexOf;
        _comparer = comparer;
        _vertices = vertices;
        _vertexView = ReadOnlyResults.List(vertices);
        _n = vertices.Length;
        _distance = distance;
        _reachable = reachable;
        _next = next;
        HasNegativeCycle = hasNegativeCycle;
    }

    /// <summary>Gets the vertices, in insertion order.</summary>
    public IReadOnlyList<TVertex> Vertices => _vertexView;

    /// <summary>Gets a value indicating whether the graph contains a negative cycle (only Floyd-Warshall reports one).</summary>
    public bool HasNegativeCycle { get; }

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

    /// <summary>Gets the vertices of a shortest path from <paramref name="source"/> to <paramref name="target"/>.</summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <returns>The vertices from source to target, or <see langword="null"/> when there is no path.</returns>
    public IReadOnlyList<TVertex>? PathBetween(TVertex source, TVertex target)
    {
        if (!TryGetCell(source, target, out _))
        {
            return null;
        }

        var s = _indexOf(source);
        var t = _indexOf(target);
        var steps = new List<TVertex> { _vertices[s] };
        var current = s;
        for (var hop = 0; hop <= _n && current != t; hop++)
        {
            var next = _next[(current * _n) + t];
            if (next < 0)
            {
                return null;
            }

            steps.Add(_vertices[next]);
            current = next;
        }

        return current == t ? steps.AsReadOnly() : null;
    }

    /// <summary>Gets the vertices of a shortest path from <paramref name="source"/> to <paramref name="target"/>.</summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <param name="path">The vertices from source to target, when there is a path.</param>
    /// <returns><see langword="true"/> when there is a path.</returns>
    public bool TryGetPath(TVertex source, TVertex target, out IReadOnlyList<TVertex> path)
    {
        var found = PathBetween(source, target);
        path = found ?? [];
        return found is not null;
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

    private sealed class Row(AllPairsShortestPathResult<TVertex, TCost> owner, int source) : IReadOnlyDictionary<TVertex, TCost>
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

/// <summary>Factory helpers for <see cref="AllPairsShortestPathResult{TVertex, TCost}"/>.</summary>
internal static class AllPairsResult
{
    public static AllPairsShortestPathResult<TVertex, TCost> Create<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, TCost[] distance, bool[] reachable, int[] next, bool hasNegativeCycle)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var vertices = topology.Vertices.AsSpan(0, topology.VertexCount).ToArray();
        return new AllPairsShortestPathResult<TVertex, TCost>(
            vertex => topology.TryGetId(vertex, out var id) ? id : -1,
            topology.Comparer,
            vertices,
            distance,
            reachable,
            next,
            hasNegativeCycle);
    }
}
