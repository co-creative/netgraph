
namespace Net.Code.Graph.Core;

/// <summary>Id-based traversal and structure engines. All are iterative: no recursion, so no stack overflow on deep graphs.</summary>
internal static class StructureCore
{
    /// <summary>Breadth-first visit order from <paramref name="start"/>.</summary>
    public static TVertex[] BreadthFirstOrder<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int start)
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
                var v = neighbors[slot];
                if (!seen[v])
                {
                    seen[v] = true;
                    queue[tail++] = v;
                }
            }
        }

        return ToVertices(topology, queue, tail);
    }

    /// <summary>Depth-first pre-order from <paramref name="start"/>, following edges in insertion order.</summary>
    public static TVertex[] DepthFirstOrder<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int start)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var order = new int[topology.VertexCount];
        var count = 0;
        var visited = new bool[topology.VertexCount];
        var stackVertex = new int[topology.VertexCount];
        var stackCursor = new int[topology.VertexCount];
        DepthFirst(topology.Offsets, topology.Neighbors, start, visited, order, ref count, finish: null, finishCount: ref count, stackVertex, stackCursor);
        return ToVertices(topology, order, count);
    }

    /// <summary>Kahn's algorithm: vertices with in-degree 0 in id order, then edges in insertion order.</summary>
    /// <returns>The order (first <c>Count</c> entries) and the remaining in-degree of every vertex; vertices left with a positive in-degree are on or behind a cycle.</returns>
    public static (int[] Order, int Count, int[] InDegree) TopologicalOrder<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var inDegree = new int[n];
        var targets = topology.Targets;
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            inDegree[targets[e]]++;
        }

        var order = new int[n];
        int head = 0, tail = 0;
        for (var v = 0; v < n; v++)
        {
            if (inDegree[v] == 0)
            {
                order[tail++] = v;
            }
        }

        var offsets = topology.Offsets;
        var neighbors = topology.Neighbors;
        while (head < tail)
        {
            var u = order[head++];
            for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
            {
                if (--inDegree[neighbors[slot]] == 0)
                {
                    order[tail++] = neighbors[slot];
                }
            }
        }

        return (order, tail, inDegree);
    }

    /// <summary>
    /// Finds one directed cycle among the vertices that Kahn's algorithm left over (remaining in-degree above zero),
    /// in O(V + E). Every leftover vertex has an incoming edge from another leftover vertex, so walking those edges
    /// backwards from the first leftover vertex must repeat a vertex; the repeated stretch is the cycle.
    /// </summary>
    /// <returns>The vertex ids of the cycle in forward order, or an empty array when nothing is left over.</returns>
    public static int[] LeftoverCycle<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int[] inDegree)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var predecessor = new int[n];
        predecessor.AsSpan().Fill(-1);
        var start = -1;
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var (s, t) = (topology.Sources[e], topology.Targets[e]);
            if (inDegree[s] > 0 && inDegree[t] > 0 && predecessor[t] < 0)
            {
                predecessor[t] = s;
            }
        }

        for (var v = 0; v < n && start < 0; v++)
        {
            if (inDegree[v] > 0)
            {
                start = v;
            }
        }

        if (start < 0)
        {
            return [];
        }

        var step = new int[n];
        step.AsSpan().Fill(-1);
        var walk = new List<int>();
        var current = start;
        while (step[current] < 0)
        {
            step[current] = walk.Count;
            walk.Add(current);
            current = predecessor[current];
        }

        var cycle = walk.GetRange(step[current], walk.Count - step[current]);
        cycle.Reverse();
        return [.. cycle];
    }

    /// <summary>
    /// Kosaraju's algorithm: finish order on the graph, then components on the reverse graph in reverse finish
    /// order. Components and the vertices inside them come out in the same order as the classic recursive form.
    /// </summary>
    public static (int[] ComponentOf, List<int[]> Components) StronglyConnectedComponents<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var visited = new bool[n];
        var finish = new int[n];
        var finishCount = 0;
        var scratch = new int[n];
        var scratchCount = 0;
        var stackVertex = new int[n];
        var stackCursor = new int[n];
        for (var v = 0; v < n; v++)
        {
            if (!visited[v])
            {
                DepthFirst(topology.Offsets, topology.Neighbors, v, visited, scratch, ref scratchCount, finish, ref finishCount, stackVertex, stackCursor);
            }
        }

        var reverse = topology.Reverse;
        Array.Clear(visited);
        var componentOf = new int[n];
        var components = new List<int[]>();
        var members = new int[n];
        for (var i = finishCount - 1; i >= 0; i--)
        {
            var root = finish[i];
            if (visited[root])
            {
                continue;
            }

            var count = 0;
            DepthFirst(reverse.Offsets, reverse.Neighbors, root, visited, members, ref count, finish: null, finishCount: ref count, stackVertex, stackCursor);
            var component = members.AsSpan(0, count).ToArray();
            foreach (var member in component)
            {
                componentOf[member] = components.Count;
            }

            components.Add(component);
        }

        return (componentOf, components);
    }

    /// <summary>
    /// Breadth-first components over edges taken in both directions, roots in id order: the connected components of an
    /// undirected graph, or the weakly connected components of a directed one.
    /// </summary>
    public static (int[] ComponentOf, List<int[]> Components) ConnectedComponents<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var adjacency = topology.BothWays;
        var offsets = adjacency.Offsets;
        var neighbors = adjacency.Neighbors;
        var seen = new bool[n];
        var queue = new int[n];
        var componentOf = new int[n];
        var components = new List<int[]>();
        for (var root = 0; root < n; root++)
        {
            if (seen[root])
            {
                continue;
            }

            int head = 0, tail = 0;
            seen[root] = true;
            queue[tail++] = root;
            while (head < tail)
            {
                var u = queue[head++];
                componentOf[u] = components.Count;
                for (var slot = offsets[u]; slot < offsets[u + 1]; slot++)
                {
                    var v = neighbors[slot];
                    if (!seen[v])
                    {
                        seen[v] = true;
                        queue[tail++] = v;
                    }
                }
            }

            components.Add(queue.AsSpan(0, tail).ToArray());
        }

        return (componentOf, components);
    }

    public static TVertex[] ToVertices<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int[] ids, int count)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = new TVertex[count];
        var all = topology.Vertices;
        for (var i = 0; i < count; i++)
        {
            vertices[i] = all[ids[i]];
        }

        return vertices;
    }

    /// <summary>
    /// Iterative depth-first search from <paramref name="start"/>, equivalent to the recursive form: records
    /// vertices in pre-order into <paramref name="preorder"/> and, when <paramref name="finish"/> is given, in
    /// post-order into it. Skips vertices already marked in <paramref name="visited"/>.
    /// </summary>
    private static void DepthFirst(
        int[] offsets,
        int[] neighbors,
        int start,
        bool[] visited,
        int[] preorder,
        ref int preorderCount,
        int[]? finish,
        ref int finishCount,
        int[] stackVertex,
        int[] stackCursor)
    {
        var depth = 0;
        visited[start] = true;
        preorder[preorderCount++] = start;
        stackVertex[0] = start;
        stackCursor[0] = offsets[start];
        depth = 1;
        while (depth > 0)
        {
            var top = depth - 1;
            var u = stackVertex[top];
            var cursor = stackCursor[top];
            var end = offsets[u + 1];
            while (cursor < end && visited[neighbors[cursor]])
            {
                cursor++;
            }

            if (cursor < end)
            {
                var v = neighbors[cursor];
                stackCursor[top] = cursor + 1;
                visited[v] = true;
                preorder[preorderCount++] = v;
                stackVertex[depth] = v;
                stackCursor[depth] = offsets[v];
                depth++;
            }
            else
            {
                depth--;
                if (finish is not null)
                {
                    finish[finishCount++] = u;
                }
            }
        }
    }
}
