using System.Numerics;
using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Core;

/// <summary>Minimum spanning forest kernels on an undirected <see cref="Topology{TVertex, TEdge}"/>.</summary>
/// <remarks>
/// Both kernels break weight ties by edge id (insertion order), so Kruskal and Prim choose the same edges
/// whenever the minimum spanning forest is unique, and always choose deterministically otherwise.
/// </remarks>
internal static class SpanningTreeCore
{
    /// <summary>Result of a kernel: chosen edge ids in selection order, total weight and component count.</summary>
    internal readonly record struct Forest<TCost>(int[] EdgeIds, int EdgeCount, TCost TotalWeight, int ComponentCount);

    public static TCost[] EvaluateWeights<TEdge, TCost>(TEdge[] edges, int edgeCount, Func<TEdge, TCost> weight)
        where TCost : struct, INumber<TCost>
    {
        var weights = new TCost[edgeCount];
        for (var e = 0; e < edgeCount; e++)
        {
            var value = weight(edges[e]);
            if (!TCost.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(weight), value, "Edge weights must be finite numbers.");
            }

            weights[e] = value;
        }

        return weights;
    }

    public static Forest<TCost> Kruskal<TVertex, TEdge, TCost>(Topology<TVertex, TEdge> topology, TCost[] weights)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var edgeCount = topology.EdgeCount;
        var order = new int[edgeCount];
        for (var e = 0; e < edgeCount; e++)
        {
            order[e] = e;
        }

        order.AsSpan().Sort((left, right) =>
        {
            var byWeight = weights[left].CompareTo(weights[right]);
            return byWeight != 0 ? byWeight : left.CompareTo(right);
        });

        var sets = new DisjointSets(topology.VertexCount);
        var chosen = new int[Math.Max(0, topology.VertexCount - 1)];
        var count = 0;
        var total = TCost.Zero;
        foreach (var e in order)
        {
            if (sets.Union(topology.Sources[e], topology.Targets[e]))
            {
                chosen[count++] = e;
                total = checked(total + weights[e]);
            }
        }

        return new(chosen, count, total, topology.VertexCount - count);
    }

    public static Forest<TCost> Prim<TVertex, TEdge, TCost>(Topology<TVertex, TEdge> topology, TCost[] weights)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var vertexCount = topology.VertexCount;
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var edgeIds = topology.EdgeIds;
        var inTree = new bool[vertexCount];
        var heap = new MinHeap<TCost>(Math.Min(neighbors.Length, 1 << 16));
        var chosen = new int[Math.Max(0, vertexCount - 1)];
        var count = 0;
        var components = 0;
        var total = TCost.Zero;

        for (var root = 0; root < vertexCount; root++)
        {
            if (inTree[root])
            {
                continue;
            }

            components++;
            inTree[root] = true;
            AddCandidates(root, ref heap);

            while (heap.TryPop(out var slot, out _))
            {
                var target = neighbors[slot];
                if (inTree[target])
                {
                    continue;
                }

                inTree[target] = true;
                var e = edgeIds[slot];
                chosen[count++] = e;
                total = checked(total + weights[e]);
                AddCandidates(target, ref heap);
            }
        }

        return new(chosen, count, total, components);

        void AddCandidates(int vertex, ref MinHeap<TCost> queue)
        {
            for (var slot = offsets[vertex]; slot < offsets[vertex + 1]; slot++)
            {
                if (!inTree[neighbors[slot]])
                {
                    queue.Push(slot, weights[edgeIds[slot]], (uint)edgeIds[slot]);
                }
            }
        }
    }

    /// <summary>Union-find with union by size and path halving; no recursion.</summary>
    private struct DisjointSets
    {
        private readonly int[] _parent;
        private readonly int[] _size;

        public DisjointSets(int count)
        {
            _parent = new int[count];
            _size = new int[count];
            for (var i = 0; i < count; i++)
            {
                _parent[i] = i;
                _size[i] = 1;
            }
        }

        public readonly bool Union(int left, int right)
        {
            left = Find(left);
            right = Find(right);
            if (left == right)
            {
                return false;
            }

            if (_size[left] < _size[right])
            {
                (left, right) = (right, left);
            }

            _parent[right] = left;
            _size[left] += _size[right];
            return true;
        }

        private readonly int Find(int vertex)
        {
            while (_parent[vertex] != vertex)
            {
                _parent[vertex] = _parent[_parent[vertex]];
                vertex = _parent[vertex];
            }

            return vertex;
        }
    }
}
