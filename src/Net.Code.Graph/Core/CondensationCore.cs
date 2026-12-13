namespace Net.Code.Graph.Core;

/// <summary>Id-based engines for the condensation and the transitive closure and reduction of directed graphs.</summary>
internal static class CondensationCore
{
    /// <summary>
    /// The edges between components: one entry per ordered pair of different components joined by an edge, in the
    /// order of the first such edge, with the ids of all such edges in insertion order.
    /// </summary>
    public static List<(int Source, int Target, List<int> EdgeIds)> CondensedEdges<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, int[] componentOf)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var pairs = new List<(int Source, int Target, List<int> EdgeIds)>();
        var indexOfPair = new Dictionary<(int, int), int>();
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var source = componentOf[topology.Sources[e]];
            var target = componentOf[topology.Targets[e]];
            if (source == target)
            {
                continue;
            }

            if (!indexOfPair.TryGetValue((source, target), out var index))
            {
                index = pairs.Count;
                indexOfPair.Add((source, target), index);
                pairs.Add((source, target, []));
            }

            pairs[index].EdgeIds.Add(e);
        }

        return pairs;
    }

    /// <summary>
    /// For every vertex, the vertices it reaches by a path of at least one edge, in id order, with the first edge from
    /// the vertex to that target in insertion order, or -1 when there is no direct edge. Works on the condensation: a
    /// bit set of reachable components per component, filled in reverse topological order.
    /// </summary>
    public static (List<int> Sources, List<int> Targets, List<int> EdgeIds) Closure<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        cancellationToken.ThrowIfCancellationRequested();
        var n = topology.VertexCount;
        var (componentOf, components) = StructureCore.StronglyConnectedComponents(topology);
        var count = components.Count;
        var words = (count + 63) >> 6;

        // A component reaches itself when it has a cycle: more than one vertex, or a self-loop.
        var cyclic = new bool[count];
        foreach (var component in components)
        {
            cyclic[componentOf[component[0]]] = component.Length > 1;
        }

        for (var e = 0; e < topology.EdgeCount; e++)
        {
            if (topology.Sources[e] == topology.Targets[e])
            {
                cyclic[componentOf[topology.Sources[e]]] = true;
            }
        }

        // Components come in topological order, so every edge between components points to a higher index.
        var reach = new ulong[count][];
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        for (var c = count - 1; c >= 0; c--)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bits = new ulong[words];
            if (cyclic[c])
            {
                bits[c >> 6] |= 1UL << c;
            }

            foreach (var u in components[c])
            {
                for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
                {
                    var d = componentOf[neighbors[slot]];
                    if (d != c && (bits[d >> 6] & (1UL << d)) == 0)
                    {
                        bits[d >> 6] |= 1UL << d;
                        Or(bits, reach[d]);
                    }
                }
            }

            reach[c] = bits;
        }

        var sources = new List<int>();
        var targets = new List<int>();
        var edgeIds = new List<int>();
        var firstEdge = new int[n];
        Array.Fill(firstEdge, -1);
        for (var u = 0; u < n; u++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (var slot = offsets[u + 1] - 1; slot >= offsets[u]; slot--)
            {
                firstEdge[neighbors[slot]] = topology.EdgeIds[slot];
            }

            var bits = reach[componentOf[u]];
            for (var v = 0; v < n; v++)
            {
                var d = componentOf[v];
                if ((bits[d >> 6] & (1UL << d)) != 0)
                {
                    sources.Add(u);
                    targets.Add(v);
                    edgeIds.Add(firstEdge[v]);
                }
            }

            for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
            {
                firstEdge[neighbors[slot]] = -1;
            }
        }

        return (sources, targets, edgeIds);
    }

    /// <summary>
    /// The ids of the edges of the transitive reduction of an acyclic graph, in insertion order: the first edge from
    /// <c>u</c> to <c>v</c> is kept when no other path leads from <c>u</c> to <c>v</c>. Returns <see langword="null"/>
    /// when the graph has a cycle.
    /// </summary>
    public static List<int>? Reduction<TVertex, TEdge>(Topology<TVertex, TEdge> topology, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        cancellationToken.ThrowIfCancellationRequested();
        var n = topology.VertexCount;
        var (order, ordered, _) = StructureCore.TopologicalOrder(topology);
        if (ordered < n)
        {
            return null;
        }

        var position = new int[n];
        for (var i = 0; i < n; i++)
        {
            position[order[i]] = i;
        }

        // Bit p of reach[u] is set when u reaches the vertex at topological position p.
        var words = (n + 63) >> 6;
        var reach = new ulong[n][];
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var kept = new List<int>();
        var children = new List<(int Position, int EdgeId)>();
        for (var i = n - 1; i >= 0; i--)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var u = order[i];
            children.Clear();
            for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
            {
                children.Add((position[neighbors[slot]], topology.EdgeIds[slot]));
            }

            // Children in topological order: a child reached through an earlier child is implied by a longer path.
            children.Sort();
            var bits = new ulong[words];
            foreach (var (p, edgeId) in children)
            {
                if ((bits[p >> 6] & (1UL << p)) != 0)
                {
                    continue;
                }

                kept.Add(edgeId);
                bits[p >> 6] |= 1UL << p;
                Or(bits, reach[order[p]]);
            }

            reach[u] = bits;
        }

        kept.Sort();
        return kept;
    }

    private static void Or(ulong[] target, ulong[] source)
    {
        for (var i = 0; i < target.Length; i++)
        {
            target[i] |= source[i];
        }
    }
}
