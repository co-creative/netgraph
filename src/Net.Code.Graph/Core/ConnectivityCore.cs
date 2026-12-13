using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.Core;

/// <summary>Articulation points and bridges of an undirected <see cref="Topology{TVertex, TEdge}"/>.</summary>
internal static class ConnectivityCore
{
    /// <summary>
    /// Runs Tarjan's low-link depth-first search without recursion, in O(V + E).
    /// </summary>
    /// <remarks>
    /// Only the edge used to enter a vertex is skipped when looking back, so a parallel edge counts as a second path
    /// and is never reported as a bridge. Self-loops never affect the result.
    /// </remarks>
    public static (bool[] IsArticulation, bool[] IsBridge) Analyze<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        var edgeIds = topology.EdgeIds;

        var discovered = new int[n];   // 0 = not visited; otherwise discovery time
        var low = new int[n];
        var parentEdge = new int[n];
        var children = new int[n];
        var cursor = new int[n];
        var stack = new int[n];
        var isArticulation = new bool[n];
        var isBridge = new bool[topology.EdgeCount];
        var time = 0;

        for (var root = 0; root < n; root++)
        {
            if (discovered[root] != 0)
            {
                continue;
            }

            var top = 0;
            Enter(root, -1);

            while (top > 0)
            {
                var v = stack[top - 1];
                if (cursor[v] < offsets[v + 1])
                {
                    var slot = cursor[v]++;
                    var edge = edgeIds[slot];
                    if (edge == parentEdge[v])
                    {
                        continue;
                    }

                    var w = neighbors[slot];
                    if (discovered[w] == 0)
                    {
                        children[v]++;
                        Enter(w, edge);
                    }
                    else
                    {
                        low[v] = Math.Min(low[v], discovered[w]);
                    }

                    continue;
                }

                top--;
                if (top == 0)
                {
                    if (children[v] > 1)
                    {
                        isArticulation[v] = true;
                    }

                    continue;
                }

                var parent = stack[top - 1];
                low[parent] = Math.Min(low[parent], low[v]);
                if (parentEdge[parent] >= 0 && low[v] >= discovered[parent])
                {
                    isArticulation[parent] = true;
                }

                if (low[v] > discovered[parent])
                {
                    isBridge[parentEdge[v]] = true;
                }
            }

            void Enter(int vertex, int viaEdge)
            {
                discovered[vertex] = low[vertex] = ++time;
                parentEdge[vertex] = viaEdge;
                cursor[vertex] = offsets[vertex];
                stack[top++] = vertex;
            }
        }

        return (isArticulation, isBridge);
    }
}
