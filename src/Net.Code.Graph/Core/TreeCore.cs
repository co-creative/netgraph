namespace Net.Code.Graph.Core;

/// <summary>Tarjan's offline lowest common ancestor algorithm on a rooted tree.</summary>
internal static class TreeCore
{
    /// <summary>
    /// The lowest common ancestor of each pair of vertex ids in the tree below <paramref name="root"/>, or -1 when a
    /// vertex of the pair is not below the root. On a directed graph the tree follows the edges from parent to child;
    /// on an undirected graph every edge but the one to the parent leads to a child. Returns null when the part of the
    /// graph reached from the root is not a tree.
    /// </summary>
    public static int[]? LowestCommonAncestors<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, int root, (int First, int Second)[] pairs)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;

        // The pairs that mention each vertex, as a linked list over 2 entries per pair.
        var firstQuery = new int[n];
        Array.Fill(firstQuery, -1);
        var nextQuery = new int[pairs.Length * 2];
        for (var q = 0; q < nextQuery.Length; q++)
        {
            var vertex = (q & 1) == 0 ? pairs[q >> 1].First : pairs[q >> 1].Second;
            nextQuery[q] = firstQuery[vertex];
            firstQuery[vertex] = q;
        }

        var answers = new int[pairs.Length];
        Array.Fill(answers, -1);
        var parent = new int[n];
        var ancestor = new int[n];
        var state = new byte[n]; // 0 unseen, 1 on the path from the root, 2 finished
        var stackVertex = new int[n];
        var stackCursor = new int[n];
        var stackEdge = new int[n];
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var edgeIds = topology.EdgeIds;
        var undirected = topology.IsUndirected;

        var depth = 1;
        stackVertex[0] = root;
        stackCursor[0] = offsets[root];
        stackEdge[0] = -1;
        parent[root] = root;
        ancestor[root] = root;
        state[root] = 1;
        while (depth > 0)
        {
            var top = depth - 1;
            var u = stackVertex[top];
            if (stackCursor[top] < offsets[u + 1])
            {
                var slot = stackCursor[top]++;
                if (undirected && edgeIds[slot] == stackEdge[top])
                {
                    continue;
                }

                var v = neighbors[slot];
                if (state[v] != 0)
                {
                    return null;
                }

                state[v] = 1;
                parent[v] = v;
                ancestor[v] = v;
                stackVertex[depth] = v;
                stackCursor[depth] = offsets[v];
                stackEdge[depth] = edgeIds[slot];
                depth++;
                continue;
            }

            state[u] = 2;
            for (var q = firstQuery[u]; q >= 0; q = nextQuery[q])
            {
                var pair = pairs[q >> 1];
                var other = (q & 1) == 0 ? pair.Second : pair.First;
                if (state[other] == 2)
                {
                    answers[q >> 1] = ancestor[Find(parent, other)];
                }
            }

            depth--;
            if (depth > 0)
            {
                var up = stackVertex[depth - 1];
                parent[Find(parent, u)] = Find(parent, up);
                ancestor[Find(parent, up)] = up;
            }
        }

        return answers;
    }

    private static int Find(int[] parent, int vertex)
    {
        var root = vertex;
        while (parent[root] != root)
        {
            root = parent[root];
        }

        while (parent[vertex] != root)
        {
            var next = parent[vertex];
            parent[vertex] = root;
            vertex = next;
        }

        return root;
    }
}
