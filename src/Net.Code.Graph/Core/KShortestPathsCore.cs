using System.Numerics;
using System.Runtime.CompilerServices;
using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.Core;

/// <summary>Every edge costs 1.</summary>
internal readonly struct UnitWeights : IEdgeWeights<int>
{
    public int this[int edge]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Prefetch(int edge)
    {
    }
}

/// <summary>
/// Weights computed by a caller-supplied selector on first use and remembered, so that repeated searches over the
/// same edges call the selector once per edge.
/// </summary>
internal readonly struct CachedWeights<TEdge, TCost>(TEdge[] edges, Func<TEdge, TCost> selector, int edgeCount) : IEdgeWeights<TCost>
{
    private readonly TCost[] _values = new TCost[edgeCount];
    private readonly bool[] _known = new bool[edgeCount];

    public TCost this[int edge]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if (!_known[edge])
            {
                _values[edge] = selector(edges[edge]);
                _known[edge] = true;
            }

            return _values[edge];
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Prefetch(int edge) => Core.Prefetch.Element(_values, edge);
}

/// <summary>Yen's k shortest loopless paths over a <see cref="Topology{TVertex, TEdge}"/>.</summary>
/// <remarks>
/// Paths are identified by their sequence of edge ids, so parallel edges give distinct paths. Each spur search is a
/// Dijkstra search that skips masked vertices and edges; the masks are generation stamps, so no graph is copied and
/// the scratch arrays are allocated once. Among candidates of equal cost, the one found first is accepted first.
/// </remarks>
internal static class KShortestPathsCore
{
    public static GraphPath<TVertex, TEdge, TCost>[] Yen<TVertex, TEdge, TCost, TWeights>(
        Topology<TVertex, TEdge> topology,
        int source,
        int target,
        int k,
        TWeights weights,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
        where TWeights : struct, IEdgeWeights<TCost>
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (source == target)
        {
            return [new GraphPath<TVertex, TEdge, TCost>([topology.Vertices[source]], [], TCost.Zero)];
        }

        var search = new MaskedSearch<TVertex, TEdge, TCost, TWeights>(topology, weights);
        search.BeginMask();
        var first = search.Run(source, target);
        if (first is null)
        {
            return [];
        }

        var accepted = new List<IdPath<TCost>> { first };
        var known = new HashSet<int[]>(EdgeSequenceComparer.Instance) { first.Edges };
        var candidates = new List<IdPath<TCost>>();
        var queue = new MinHeap<TCost>(16);

        while (accepted.Count < k)
        {
            var previous = accepted[^1];
            var rootCost = TCost.Zero;
            for (var i = 0; i < previous.Edges.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var root = previous.Edges.AsSpan(0, i);

                search.BeginMask();
                foreach (var path in accepted)
                {
                    if (path.Edges.Length > i && path.Edges.AsSpan(0, i).SequenceEqual(root))
                    {
                        search.BlockEdge(path.Edges[i]);
                    }
                }

                for (var j = 0; j < i; j++)
                {
                    search.BlockVertex(previous.Vertices[j]);
                }

                var spur = search.Run(previous.Vertices[i], target);
                if (spur is not null)
                {
                    int[] edges = [.. root, .. spur.Edges];
                    if (known.Add(edges))
                    {
                        int[] vertices = [.. previous.Vertices.AsSpan(0, i), .. spur.Vertices];
                        var cost = checked(rootCost + spur.Cost);
                        candidates.Add(new IdPath<TCost>(vertices, edges, cost));
                        queue.Push(candidates.Count - 1, cost);
                    }
                }

                rootCost = checked(rootCost + weights[previous.Edges[i]]);
            }

            if (!queue.TryPop(out var best, out _))
            {
                break;
            }

            accepted.Add(candidates[best]);
        }

        var result = new GraphPath<TVertex, TEdge, TCost>[accepted.Count];
        for (var p = 0; p < result.Length; p++)
        {
            result[p] = ToGraphPath(topology, accepted[p]);
        }

        return result;
    }

    private static GraphPath<TVertex, TEdge, TCost> ToGraphPath<TVertex, TEdge, TCost>(Topology<TVertex, TEdge> topology, IdPath<TCost> path)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var vertices = new TVertex[path.Vertices.Length];
        for (var i = 0; i < vertices.Length; i++)
        {
            vertices[i] = topology.Vertices[path.Vertices[i]];
        }

        var edges = new TEdge[path.Edges.Length];
        for (var i = 0; i < edges.Length; i++)
        {
            edges[i] = topology.Edges[path.Edges[i]];
        }

        return new GraphPath<TVertex, TEdge, TCost>(vertices, edges, path.Cost);
    }

    /// <summary>A path as vertex ids and edge ids; <c>Vertices.Length == Edges.Length + 1</c>.</summary>
    private sealed record IdPath<TCost>(int[] Vertices, int[] Edges, TCost Cost);

    /// <summary>Compares edge-id sequences by content.</summary>
    private sealed class EdgeSequenceComparer : IEqualityComparer<int[]>
    {
        public static readonly EdgeSequenceComparer Instance = new();

        public bool Equals(int[]? x, int[]? y) => x.AsSpan().SequenceEqual(y);

        public int GetHashCode(int[] obj)
        {
            var hash = new HashCode();
            hash.AddBytes(System.Runtime.InteropServices.MemoryMarshal.AsBytes(obj.AsSpan()));
            return hash.ToHashCode();
        }
    }

    /// <summary>
    /// Dijkstra's algorithm with vertex and edge masks, reusing its arrays from one search to the next. It settles
    /// ties and examines edges in the same order as <see cref="ShortestPathCore.Dijkstra"/>, so an unmasked search
    /// finds the same path.
    /// </summary>
    private sealed class MaskedSearch<TVertex, TEdge, TCost, TWeights>
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
        where TWeights : struct, IEdgeWeights<TCost>
    {
        private readonly Topology<TVertex, TEdge> _topology;
        private readonly TWeights _weights;
        private readonly TCost[] _cost;
        private readonly int[] _parentEdge;
        private readonly int[] _seen;
        private readonly int[] _final;
        private readonly int[] _blockedVertex;
        private readonly int[] _blockedEdge;
        private MinHeap<TCost> _heap;
        private int _generation;

        public MaskedSearch(Topology<TVertex, TEdge> topology, TWeights weights)
        {
            _topology = topology;
            _weights = weights;
            var n = topology.VertexCount;
            _cost = new TCost[n];
            _parentEdge = new int[n];
            _seen = new int[n];
            _final = new int[n];
            _blockedVertex = new int[n];
            _blockedEdge = new int[topology.EdgeCount];
            _heap = new MinHeap<TCost>(Math.Min(n, 1024));
        }

        /// <summary>Clears every mask and every label of the previous search.</summary>
        public void BeginMask() => _generation++;

        public void BlockVertex(int vertex) => _blockedVertex[vertex] = _generation;

        public void BlockEdge(int edge) => _blockedEdge[edge] = _generation;

        /// <summary>The cheapest path from <paramref name="source"/> to <paramref name="target"/> avoiding the masks, or <see langword="null"/>.</summary>
        public IdPath<TCost>? Run(int source, int target)
        {
            var generation = _generation;
            var offsets = _topology.Offsets;
            var neighbors = _topology.Neighbors;
            var edgeIds = _topology.EdgeIds;

            _heap.Clear();
            _seen[source] = generation;
            _cost[source] = TCost.Zero;
            _parentEdge[source] = -1;
            _heap.Push(source, TCost.Zero);

            while (_heap.TryPop(out var u, out _))
            {
                if (_final[u] == generation)
                {
                    continue;
                }

                _final[u] = generation;
                if (u == target)
                {
                    return BuildPath(source, target);
                }

                var costU = _cost[u];
                for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
                {
                    var edge = edgeIds[slot];
                    var v = neighbors[slot];
                    if (_blockedEdge[edge] == generation || _blockedVertex[v] == generation || _final[v] == generation)
                    {
                        continue;
                    }

                    var weight = _weights[edge];
                    ShortestPathCore.RequireNonNegative(weight);
                    var candidate = checked(costU + weight);
                    if (_seen[v] == generation && candidate >= _cost[v])
                    {
                        continue;
                    }

                    _seen[v] = generation;
                    _cost[v] = candidate;
                    _parentEdge[v] = edge;
                    _heap.Push(v, candidate);
                }
            }

            return null;
        }

        private IdPath<TCost> BuildPath(int source, int target)
        {
            var length = 0;
            for (var v = target; v != source; v = Previous(v))
            {
                length++;
            }

            var vertices = new int[length + 1];
            var edges = new int[length];
            var current = target;
            for (var i = length; i > 0; i--)
            {
                vertices[i] = current;
                edges[i - 1] = _parentEdge[current];
                current = Previous(current);
            }

            vertices[0] = source;
            return new IdPath<TCost>(vertices, edges, _cost[target]);
        }

        private int Previous(int vertex)
        {
            var edge = _parentEdge[vertex];
            return _topology.IsUndirected ? _topology.Opposite(edge, vertex) : _topology.Sources[edge];
        }
    }
}
