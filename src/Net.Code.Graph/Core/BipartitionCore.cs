namespace Net.Code.Graph.Core;

/// <summary>Two-coloring of an undirected <see cref="Topology{TVertex, TEdge}"/> by breadth-first search.</summary>
internal static class BipartitionCore
{
    /// <summary>
    /// Colors every component breadth-first from its first vertex in id order (side 0), in O(V + E). Stops at the first
    /// edge whose endpoints get the same side and returns the odd cycle it closes: the two tree paths from the edge's
    /// endpoints up to their nearest common ancestor, joined by the edge. A self-loop is an odd cycle of one vertex.
    /// </summary>
    /// <returns>
    /// The side (0 or 1) of every vertex id and <see langword="null"/>, or, when the graph is not bipartite, a partial
    /// coloring and the vertex ids of an odd cycle in order.
    /// </returns>
    public static (int[] Side, int[]? OddCycle) TwoColor<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var side = new int[n];
        side.AsSpan().Fill(-1);
        var parent = new int[n];
        var depth = new int[n];
        var queue = new int[n];
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        for (var root = 0; root < n; root++)
        {
            if (side[root] >= 0)
            {
                continue;
            }

            int head = 0, tail = 0;
            side[root] = 0;
            parent[root] = -1;
            queue[tail++] = root;
            while (head < tail)
            {
                var u = queue[head++];
                for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
                {
                    var v = neighbors[slot];
                    if (side[v] < 0)
                    {
                        side[v] = 1 - side[u];
                        parent[v] = u;
                        depth[v] = depth[u] + 1;
                        queue[tail++] = v;
                    }
                    else if (side[v] == side[u])
                    {
                        return (side, OddCycle(u, v, parent, depth));
                    }
                }
            }
        }

        return (side, null);
    }

    /// <summary>Joins the tree paths from <paramref name="u"/> and <paramref name="v"/> to their nearest common ancestor.</summary>
    private static int[] OddCycle(int u, int v, int[] parent, int[] depth)
    {
        if (u == v)
        {
            return [u];
        }

        var up = new List<int>();
        var down = new List<int>();
        var (a, b) = (u, v);
        while (depth[a] > depth[b])
        {
            up.Add(a);
            a = parent[a];
        }

        while (depth[b] > depth[a])
        {
            down.Add(b);
            b = parent[b];
        }

        while (a != b)
        {
            up.Add(a);
            down.Add(b);
            (a, b) = (parent[a], parent[b]);
        }

        // Ancestor first, then down to u, across the edge to v, and back up towards the ancestor.
        up.Add(a);
        up.Reverse();
        up.AddRange(down);
        return [.. up];
    }
}
