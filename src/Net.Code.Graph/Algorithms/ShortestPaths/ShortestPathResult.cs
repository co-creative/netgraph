using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Shortest paths from one source vertex: the distance to, and a shortest path to, every vertex the search reached.
/// </summary>
/// <remarks>
/// Only vertices whose distance is final are reported. A search that stopped early (at a target or goal) reports
/// the vertices it settled before stopping. Vertices that are unreachable, or not in the graph at all, have no
/// distance and no path; queries about them return <see langword="null"/> or <see langword="false"/>.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
/// <typeparam name="TCost">The cost type, for example <see cref="int"/> or <see cref="double"/>.</typeparam>
public sealed class ShortestPathResult<TVertex, TEdge, TCost>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
    where TCost : struct, INumber<TCost>
{
    private readonly Topology<TVertex, TEdge> _topology;
    private readonly int _source;
    private readonly TCost[] _cost;
    private readonly int[] _parentEdge;
    private readonly bool[] _final;
    private DistanceView? _distances;

    internal ShortestPathResult(Topology<TVertex, TEdge> topology, int source, TCost[] cost, int[] parentEdge, bool[] final)
    {
        _topology = topology;
        _source = source;
        _cost = cost;
        _parentEdge = parentEdge;
        _final = final;
    }

    /// <summary>Gets the source vertex.</summary>
    public TVertex Source => _topology.Vertices[_source];

    /// <summary>Gets the distance to every reached vertex, enumerated in vertex insertion order.</summary>
    public IReadOnlyDictionary<TVertex, TCost> Distances => _distances ??= new DistanceView(this);

    /// <summary>Determines whether a path from the source to <paramref name="vertex"/> was found.</summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns><see langword="true"/> when the vertex was reached.</returns>
    public bool IsReachable(TVertex vertex) => TryGetIndex(vertex, out _);

    /// <summary>Gets the shortest distance from the source to <paramref name="vertex"/>.</summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The distance, or <see langword="null"/> when the vertex was not reached.</returns>
    public TCost? DistanceTo(TVertex vertex) => TryGetIndex(vertex, out var id) ? _cost[id] : null;

    /// <summary>Gets the shortest distance from the source to <paramref name="vertex"/>.</summary>
    /// <param name="vertex">The vertex.</param>
    /// <param name="distance">The distance, when the vertex was reached.</param>
    /// <returns><see langword="true"/> when the vertex was reached.</returns>
    public bool TryGetDistance(TVertex vertex, out TCost distance)
    {
        if (TryGetIndex(vertex, out var id))
        {
            distance = _cost[id];
            return true;
        }

        distance = default;
        return false;
    }

    /// <summary>Gets a shortest path from the source to <paramref name="target"/>.</summary>
    /// <param name="target">The target vertex.</param>
    /// <returns>The path, or <see langword="null"/> when the target was not reached.</returns>
    public GraphPath<TVertex, TEdge, TCost>? PathTo(TVertex target) =>
        TryGetIndex(target, out var id) ? PathBuilder.Build(_topology, _source, id, _parentEdge, _cost[id]) : null;

    /// <summary>Gets a shortest path from the source to <paramref name="target"/>.</summary>
    /// <param name="target">The target vertex.</param>
    /// <param name="path">The path, when the target was reached.</param>
    /// <returns><see langword="true"/> when the target was reached.</returns>
    public bool TryGetPath(TVertex target, [NotNullWhen(true)] out GraphPath<TVertex, TEdge, TCost>? path)
    {
        path = PathTo(target);
        return path is not null;
    }

    private bool TryGetIndex(TVertex vertex, out int id)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _topology.TryGetId(vertex, out id) && _final[id];
    }

    private sealed class DistanceView(ShortestPathResult<TVertex, TEdge, TCost> owner) : IReadOnlyDictionary<TVertex, TCost>
    {
        private int _count = -1;

        public int Count
        {
            get
            {
                if (_count < 0)
                {
                    _count = owner._final.AsSpan(0, owner._topology.VertexCount).Count(true);
                }

                return _count;
            }
        }

        public TCost this[TVertex key] =>
            owner.TryGetDistance(key, out var distance) ? distance : throw new KeyNotFoundException($"The vertex '{key}' was not reached.");

        public IEnumerable<TVertex> Keys => this.Select(pair => pair.Key);

        public IEnumerable<TCost> Values => this.Select(pair => pair.Value);

        public bool ContainsKey(TVertex key) => owner.IsReachable(key);

        public bool TryGetValue(TVertex key, out TCost value) => owner.TryGetDistance(key, out value);

        public IEnumerator<KeyValuePair<TVertex, TCost>> GetEnumerator()
        {
            for (var id = 0; id < owner._topology.VertexCount; id++)
            {
                if (owner._final[id])
                {
                    yield return new(owner._topology.Vertices[id], owner._cost[id]);
                }
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

/// <summary>Rebuilds paths from parent-edge arrays.</summary>
internal static class PathBuilder
{
    /// <summary>
    /// Walks parent edges from <paramref name="target"/> back to <paramref name="source"/>. Returns <see langword="null"/>
    /// when the walk does not reach the source within <c>VertexCount</c> steps (a predecessor cycle, which only a
    /// negative cycle can create).
    /// </summary>
    public static GraphPath<TVertex, TEdge, TCost>? Build<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, int source, int target, int[] parentEdge, TCost cost)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var edgeCount = 0;
        for (var v = target; v != source; v = Previous(topology, parentEdge[v], v))
        {
            if (parentEdge[v] < 0 || ++edgeCount > topology.VertexCount)
            {
                return null;
            }
        }

        var vertices = new TVertex[edgeCount + 1];
        var edges = new TEdge[edgeCount];
        var current = target;
        for (var i = edgeCount; i > 0; i--)
        {
            var edge = parentEdge[current];
            vertices[i] = topology.Vertices[current];
            edges[i - 1] = topology.Edges[edge];
            current = Previous(topology, edge, current);
        }

        vertices[0] = topology.Vertices[source];
        return new GraphPath<TVertex, TEdge, TCost>(vertices, edges, cost);
    }

    private static int Previous<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int edge, int vertex)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        edge < 0 ? vertex : topology.IsUndirected ? topology.Opposite(edge, vertex) : topology.Sources[edge];
}
