namespace Net.Code.Graph.Core;

/// <summary>Eulerian paths and circuits of an undirected <see cref="Topology{TVertex, TEdge}"/>.</summary>
internal static class EulerianCore
{
    /// <summary>Outcome of the analysis: the vertex and edge id sequences are empty when there is no traversal.</summary>
    internal readonly record struct Traversal(bool HasPath, bool HasCircuit, int[] VertexIds, int[] EdgeIds);

    /// <summary>
    /// Checks the degree and connectivity conditions, then builds the traversal with Hierholzer's algorithm, without
    /// recursion, in O(V + E). The walk starts at the first odd-degree vertex, or else at the first vertex with an edge,
    /// and always takes the first unused edge in insertion order.
    /// </summary>
    public static Traversal Analyze<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var edgeCount = topology.EdgeCount;
        if (edgeCount == 0)
        {
            return new Traversal(true, true, n > 0 ? [0] : [], []);
        }

        // A self-loop adds two to the degree of its vertex.
        var degree = new int[n];
        for (var e = 0; e < edgeCount; e++)
        {
            degree[topology.Sources[e]]++;
            degree[topology.Targets[e]]++;
        }

        var first = Array.FindIndex(degree, d => d > 0);
        if (!EdgesAreConnected(topology, degree, first))
        {
            return new Traversal(false, false, [], []);
        }

        var oddCount = 0;
        var firstOdd = -1;
        for (var v = 0; v < n; v++)
        {
            if (degree[v] % 2 != 0)
            {
                oddCount++;
                firstOdd = firstOdd < 0 ? v : firstOdd;
            }
        }

        if (oddCount is not (0 or 2))
        {
            return new Traversal(false, false, [], []);
        }

        var (vertexIds, edgeIds) = Hierholzer(topology, oddCount == 2 ? firstOdd : first);
        return new Traversal(true, oddCount == 0, vertexIds, edgeIds);
    }

    /// <summary>Whether every vertex with an edge is reachable from <paramref name="start"/>.</summary>
    private static bool EdgesAreConnected<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int[] degree, int start)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var seen = new bool[topology.VertexCount];
        var queue = new int[topology.VertexCount];
        int head = 0, tail = 0;
        seen[start] = true;
        queue[tail++] = start;
        while (head < tail)
        {
            var u = queue[head++];
            for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
            {
                if (!seen[neighbors[slot]])
                {
                    seen[neighbors[slot]] = true;
                    queue[tail++] = neighbors[slot];
                }
            }
        }

        for (var v = 0; v < degree.Length; v++)
        {
            if (degree[v] > 0 && !seen[v])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Iterative Hierholzer walk. Vertices leave the stack in reverse traversal order, each with the edge that led to
    /// it, so both sequences are filled from the back.
    /// </summary>
    private static (int[] VertexIds, int[] EdgeIds) Hierholzer<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int start)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var edgeCount = topology.EdgeCount;
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var adjacentEdges = topology.EdgeIds;
        var cursor = offsets.AsSpan(0, topology.VertexCount).ToArray();
        var used = new bool[edgeCount];
        var stackVertex = new int[edgeCount + 1];
        var stackEdge = new int[edgeCount + 1];
        var vertexIds = new int[edgeCount + 1];
        var edgeIds = new int[edgeCount];
        int vertexTail = vertexIds.Length, edgeTail = edgeIds.Length;

        var depth = 0;
        stackVertex[depth] = start;
        stackEdge[depth++] = -1;
        while (depth > 0)
        {
            var u = stackVertex[depth - 1];
            var slot = cursor[u];
            var end = offsets[u + 1];
            while (slot < end && used[adjacentEdges[slot]])
            {
                slot++;
            }

            cursor[u] = slot;
            if (slot < end)
            {
                var e = adjacentEdges[slot];
                used[e] = true;
                stackVertex[depth] = neighbors[slot];
                stackEdge[depth++] = e;
                continue;
            }

            depth--;
            vertexIds[--vertexTail] = u;
            if (stackEdge[depth] >= 0)
            {
                edgeIds[--edgeTail] = stackEdge[depth];
            }
        }

        return (vertexIds, edgeIds);
    }
}
