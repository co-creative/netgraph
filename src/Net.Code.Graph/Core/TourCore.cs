namespace Net.Code.Graph.Core;

/// <summary>Nearest-neighbor and 2-opt tour heuristics over shortest-path distances.</summary>
internal static class TourCore
{
    /// <summary>
    /// Shortest-path distances between every pair of vertices of an undirected topology, and the edge by which each
    /// vertex is reached from each source (-1 for the source itself and for unreachable vertices).
    /// </summary>
    public static (double[,] Distance, int[,] Via) AllPairs<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, double[] weights, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var distance = new double[n, n];
        var via = new int[n, n];
        var queue = new PriorityQueue<int, double>();
        var done = new bool[n];
        for (var source = 0; source < n; source++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Array.Clear(done);
            for (var v = 0; v < n; v++)
            {
                distance[source, v] = double.PositiveInfinity;
                via[source, v] = -1;
            }

            distance[source, source] = 0d;
            queue.Enqueue(source, 0d);
            while (queue.TryDequeue(out var u, out var d))
            {
                if (done[u])
                {
                    continue;
                }

                done[u] = true;
                for (var slot = topology.Offsets[u]; slot < topology.Offsets[u + 1]; slot++)
                {
                    var v = topology.Neighbors[slot];
                    var edge = topology.EdgeIds[slot];
                    var candidate = d + weights[edge];
                    if (candidate < distance[source, v])
                    {
                        distance[source, v] = candidate;
                        via[source, v] = edge;
                        queue.Enqueue(v, candidate);
                    }
                }
            }
        }

        return (distance, via);
    }

    /// <summary>
    /// A tour through every vertex from <paramref name="start"/>: nearest neighbor first (ties to the lowest id), then
    /// 2-opt moves until none shortens the tour.
    /// </summary>
    public static int[] Tour(double[,] distance, int start, CancellationToken cancellationToken)
    {
        var n = distance.GetLength(0);
        var tour = new int[n];
        var visited = new bool[n];
        tour[0] = start;
        visited[start] = true;
        for (var i = 1; i < n; i++)
        {
            var at = tour[i - 1];
            var next = -1;
            for (var v = 0; v < n; v++)
            {
                if (!visited[v] && (next < 0 || distance[at, v] < distance[at, next]))
                {
                    next = v;
                }
            }

            tour[i] = next;
            visited[next] = true;
        }

        // 2-opt: replace edges a-b and c-d by a-c and b-d, reversing the stretch from b to c, while that shortens the tour.
        bool improved;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            improved = false;
            for (var i = 0; i < n - 2; i++)
            {
                for (var j = i + 2; j < n; j++)
                {
                    var (a, b, c, d) = (tour[i], tour[i + 1], tour[j], tour[(j + 1) % n]);
                    if (d == a)
                    {
                        continue;
                    }

                    var before = distance[a, b] + distance[c, d];
                    var after = distance[a, c] + distance[b, d];
                    if (after < before - (1e-12 * Math.Max(1d, before)))
                    {
                        Array.Reverse(tour, i + 1, j - i);
                        improved = true;
                    }
                }
            }
        }
        while (improved);

        return tour;
    }
}
