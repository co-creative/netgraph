namespace Net.Code.Graph.Core;

/// <summary>Hierholzer's algorithm on a directed topology.</summary>
internal static class DirectedEulerianCore
{
    /// <summary>
    /// The Eulerian trail of a directed graph as vertex ids and edge ids, and whether it is a circuit; null arrays when
    /// the graph has no Eulerian trail.
    /// </summary>
    public static (int[]? Vertices, int[]? Edges, bool Circuit) DirectedTrail<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var m = topology.EdgeCount;
        if (m == 0)
        {
            return (n > 0 ? [0] : [], [], true);
        }

        var balance = new int[n];
        for (var e = 0; e < m; e++)
        {
            balance[topology.Sources[e]]++;
            balance[topology.Targets[e]]--;
        }

        int start = -1, extraOut = 0, extraIn = 0;
        for (var v = 0; v < n; v++)
        {
            switch (balance[v])
            {
                case 0:
                    break;
                case 1:
                    extraOut++;
                    start = v;
                    break;
                case -1:
                    extraIn++;
                    break;
                default:
                    return (null, null, false);
            }
        }

        if (extraOut != extraIn || extraOut > 1)
        {
            return (null, null, false);
        }

        var circuit = extraOut == 0;
        if (circuit)
        {
            start = topology.Sources[0];
            for (var v = 0; v < n; v++)
            {
                if (topology.Degree(v) > 0)
                {
                    start = v;
                    break;
                }
            }
        }

        // Hierholzer: walk unused edges until stuck, then back up; the vertices come off the stack in reverse order.
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var edgeIds = topology.EdgeIds;
        var next = offsets.AsSpan(0, n).ToArray();
        var stackVertex = new int[m + 1];
        var stackEdge = new int[m + 1];
        var vertices = new int[m + 1];
        var edges = new int[m];
        int depth = 0, written = 0;
        stackVertex[0] = start;
        stackEdge[0] = -1;
        depth = 1;
        while (depth > 0)
        {
            var u = stackVertex[depth - 1];
            if (next[u] < offsets[u + 1])
            {
                var slot = next[u]++;
                stackVertex[depth] = neighbors[slot];
                stackEdge[depth] = edgeIds[slot];
                depth++;
                continue;
            }

            depth--;
            vertices[m - written] = u;
            if (stackEdge[depth] >= 0)
            {
                edges[m - 1 - written] = stackEdge[depth];
            }

            written++;
        }

        // Fewer edges than the graph has: the vertices with edges are not connected.
        return written == m + 1 ? (vertices, edges, circuit) : (null, null, false);
    }
}
