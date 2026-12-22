namespace Net.Code.Graph.Core;

/// <summary>Wilson's algorithm for random spanning trees.</summary>
internal static class RandomTreeCore
{
    /// <summary>The edge ids of a random spanning forest of an undirected graph, rooted at the first vertex of each component.</summary>
    public static List<int> Forest<TVertex, TEdge>(Topology<TVertex, TEdge> topology, Func<TEdge, double>? weight, int? seed, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var cumulative = Weights(topology, weight);
        var usable = Usable(topology, cumulative);
        var reached = new bool[topology.VertexCount];
        var inTree = new bool[topology.VertexCount];
        for (var v = 0; v < reached.Length; v++)
        {
            if (!reached[v])
            {
                inTree[v] = true;
                MarkLeadingTo(topology, usable, v, reached);
            }
        }

        return Grow(topology, cumulative, inTree, seed, cancellationToken);
    }

    /// <summary>The edge ids of a random tree whose edges lead every vertex to <paramref name="root"/>.</summary>
    public static List<int> TreeTo<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int root, Func<TEdge, double>? weight, int? seed, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var cumulative = Weights(topology, weight);
        var reached = new bool[topology.VertexCount];
        MarkLeadingTo(topology, Usable(topology, cumulative), root, reached);
        var lost = Array.IndexOf(reached, false);
        if (lost >= 0)
        {
            throw new InvalidOperationException($"The vertex '{topology.Vertices[lost]}' cannot reach the root '{topology.Vertices[root]}'.");
        }

        var inTree = new bool[topology.VertexCount];
        inTree[root] = true;
        return Grow(topology, cumulative, inTree, seed, cancellationToken);
    }

    /// <summary>
    /// From every vertex outside the tree, walks at random until the tree and keeps the last edge taken from each vertex,
    /// which is the walk without its loops.
    /// </summary>
    private static List<int> Grow<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, double[]? cumulative, bool[] inTree, int? seed, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        cancellationToken.ThrowIfCancellationRequested();
        var random = seed is { } value ? new Random(value) : new Random();
        var offsets = topology.Offsets;
        var last = new int[topology.VertexCount];
        var edges = new List<int>();
        var steps = 0;
        for (var start = 0; start < inTree.Length; start++)
        {
            for (var v = start; !inTree[v]; v = topology.Neighbors[last[v]])
            {
                if ((++steps & 0xFFFF) == 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }

                int from = offsets[v], to = offsets[v + 1];
                last[v] = cumulative is null
                    ? from + random.Next(to - from)
                    : RandomWalkCore.Choose(cumulative, from, to, random.NextDouble() * cumulative[to - 1]);
            }

            for (var v = start; !inTree[v]; v = topology.Neighbors[last[v]])
            {
                inTree[v] = true;
                edges.Add(topology.EdgeIds[last[v]]);
            }
        }

        return edges;
    }

    private static double[]? Weights<TVertex, TEdge>(Topology<TVertex, TEdge> topology, Func<TEdge, double>? weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        if (weight is null)
        {
            return null;
        }

        var cumulative = RandomWalkCore.CumulativeWeights(topology, weight);
        return Array.TrueForAll(cumulative, double.IsFinite)
            ? cumulative
            : throw new ArgumentOutOfRangeException(nameof(weight), "The weights at a vertex must add up to a finite number.");
    }

    /// <summary>
    /// For every edge, whether a walk can take it from its source (bit 0) and from its target (bit 1). An edge of weight
    /// 0 cannot be taken, and neither can one whose weight is lost in the rounding of the running total.
    /// </summary>
    private static byte[] Usable<TVertex, TEdge>(Topology<TVertex, TEdge> topology, double[]? cumulative)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var usable = new byte[topology.EdgeCount];
        for (var v = 0; v < topology.VertexCount; v++)
        {
            var before = 0d;
            for (var slot = topology.Offsets[v]; slot < topology.Offsets[v + 1]; slot++)
            {
                if (cumulative is null || cumulative[slot] > before)
                {
                    var e = topology.EdgeIds[slot];
                    usable[e] |= (byte)((topology.Sources[e] == v ? 1 : 0) | (topology.Targets[e] == v ? 2 : 0));
                }

                before = cumulative is null ? 0d : cumulative[slot];
            }
        }

        return usable;
    }

    /// <summary>Marks every vertex from which a walk can come to <paramref name="root"/>.</summary>
    private static void MarkLeadingTo<TVertex, TEdge>(Topology<TVertex, TEdge> topology, byte[] usable, int root, bool[] reached)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var reverse = topology.Reverse;
        var stack = new Stack<int>();
        reached[root] = true;
        stack.Push(root);
        while (stack.TryPop(out var v))
        {
            for (var slot = reverse.Offsets[v]; slot < reverse.Offsets[v + 1]; slot++)
            {
                var from = reverse.Neighbors[slot];
                var side = topology.Sources[reverse.EdgeIds[slot]] == from ? 1 : 2;
                if (!reached[from] && (usable[reverse.EdgeIds[slot]] & side) != 0)
                {
                    reached[from] = true;
                    stack.Push(from);
                }
            }
        }
    }
}
