namespace Net.Code.Graph.Core;

/// <summary>Global edge and vertex connectivity of an undirected <see cref="Topology{TVertex, TEdge}"/>.</summary>
/// <remarks>
/// Both measures are computed with unit-capacity maximum flows on a <see cref="ResidualNetwork{TCapacity}"/> that is
/// built once and reset between pairs. Every flow stops as soon as it reaches the best value found so far, which
/// starts at the minimum degree, because the result is never larger than that.
/// </remarks>
internal static class ResilienceCore
{
    /// <summary>Capacity of an arc that stands for an edge in the split-vertex network: larger than any vertex cut.</summary>
    private const int Unbounded = int.MaxValue / 2;

    /// <summary>Connectivity of the graph, and its edge and vertex connectivity capped at the minimum degree.</summary>
    /// <remarks>
    /// A graph with at most one vertex is connected with both measures 0; a disconnected graph has both measures 0.
    /// Self-loops count two towards a degree and never carry flow.
    /// </remarks>
    public static (bool IsConnected, int EdgeConnectivity, int VertexConnectivity) Analyze<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        if (n <= 1)
        {
            return (true, 0, 0);
        }

        var (_, components) = StructureCore.ConnectedComponents(topology);
        if (components.Count > 1)
        {
            return (false, 0, 0);
        }

        var degree = new int[n];
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            degree[topology.Sources[e]]++;
            degree[topology.Targets[e]]++;
        }

        var minimumDegree = degree.Min();
        return (true, EdgeConnectivity(topology, minimumDegree, cancellationToken), VertexConnectivity(topology, minimumDegree, cancellationToken));
    }

    /// <summary>
    /// The fewest edges whose removal disconnects the graph: a minimum cut separates vertex 0 from some other vertex, so
    /// the smallest flow from vertex 0 to each other vertex is the answer. O(V · λ · (V + E)).
    /// </summary>
    private static int EdgeConnectivity<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int minimumDegree, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var from = new List<int>();
        var to = new List<int>();
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var (u, v) = (topology.Sources[e], topology.Targets[e]);
            if (u != v)
            {
                from.Add(u);
                to.Add(v);
                from.Add(v);
                to.Add(u);
            }
        }

        var network = new ResidualNetwork<int>(topology.VertexCount, [.. from], [.. to], Enumerable.Repeat(1, from.Count).ToArray());
        var best = minimumDegree;
        for (var target = 1; target < topology.VertexCount; target++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            network.Reset();
            best = Math.Min(best, network.MaxFlow(0, target, best, cancellationToken));
        }

        return best;
    }

    /// <summary>
    /// The fewest vertices whose removal disconnects the graph, or the minimum degree when that is smaller or no two
    /// vertices are non-adjacent. Every vertex is split into an in-copy and an out-copy joined by a unit arc, and the
    /// flow between two non-adjacent vertices counts internally disjoint paths. Following Even, only pairs whose first
    /// vertex is among the first κ + 1 need checking: a minimum separator misses one of them, and the earliest vertex
    /// it misses is separated from a later one. O(κ · V · κ · (V + E)).
    /// </summary>
    private static int VertexConnectivity<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int minimumDegree, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        if (n == 2)
        {
            return Math.Min(1, minimumDegree);
        }

        var from = new List<int>();
        var to = new List<int>();
        var capacity = new List<int>();
        for (var v = 0; v < n; v++)
        {
            from.Add(In(v));
            to.Add(Out(v));
            capacity.Add(1);
        }

        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var (u, v) = (topology.Sources[e], topology.Targets[e]);
            if (u != v)
            {
                from.Add(Out(u));
                to.Add(In(v));
                capacity.Add(Unbounded);
                from.Add(Out(v));
                to.Add(In(u));
                capacity.Add(Unbounded);
            }
        }

        var network = new ResidualNetwork<int>(2 * n, [.. from], [.. to], [.. capacity]);
        var adjacentTo = new int[n];
        adjacentTo.AsSpan().Fill(-1);
        var best = minimumDegree;
        for (var source = 0; source <= best && source < n; source++)
        {
            for (var slot = topology.Offsets[source]; slot < topology.Offsets[source + 1]; slot++)
            {
                adjacentTo[topology.Neighbors[slot]] = source;
            }

            for (var target = source + 1; target < n; target++)
            {
                if (adjacentTo[target] == source)
                {
                    continue;
                }

                cancellationToken.ThrowIfCancellationRequested();
                network.Reset();
                best = Math.Min(best, network.MaxFlow(Out(source), In(target), best, cancellationToken));
            }
        }

        return best;

        static int In(int vertex) => 2 * vertex;

        static int Out(int vertex) => (2 * vertex) + 1;
    }
}
