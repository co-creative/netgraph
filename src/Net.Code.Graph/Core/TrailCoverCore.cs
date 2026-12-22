namespace Net.Code.Graph.Core;

/// <summary>The fewest trails that use every edge once.</summary>
internal static class TrailCoverCore
{
    /// <summary>
    /// Adds virtual edges until every component has an Eulerian circuit, walks it with Hierholzer's algorithm and cuts
    /// it at the virtual edges. A component with <c>k &gt; 0</c> virtual edges gives <c>k</c> trails, and since it needs
    /// at least <c>k</c>, none of them is empty.
    /// </summary>
    public static List<(int[] VertexIds, int[] EdgeIds)> Cover<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var trails = new List<(int[] VertexIds, int[] EdgeIds)>();
        var real = topology.EdgeCount;
        var (_, components) = StructureCore.ConnectedComponents(topology);
        var (virtualSources, virtualTargets) = VirtualEdges(topology, components);

        // The adjacency of the real edges, with the virtual edges of each vertex in a linked list next to it.
        var undirected = topology.IsUndirected;
        var firstVirtual = new int[topology.VertexCount];
        Array.Fill(firstVirtual, -1);
        var nextVirtual = new int[virtualSources.Count * 2];
        for (var i = virtualSources.Count - 1; i >= 0; i--)
        {
            Link(virtualSources[i], 2 * i);
            if (undirected)
            {
                Link(virtualTargets[i], (2 * i) + 1);
            }
        }

        var cursor = topology.Offsets.AsSpan(0, topology.VertexCount).ToArray();
        var used = new bool[real];
        var usedVirtual = new bool[virtualSources.Count];
        var stack = new List<(int Vertex, int Edge)>();
        var vertices = new List<int>();
        var edges = new List<int>();
        foreach (var component in components)
        {
            var start = component[0];
            if (component.Length == 1 && topology.Degree(start) == 0)
            {
                continue;
            }

            // Vertices leave the stack in reverse walking order, each with the edge that led to it (-1 for a virtual one).
            vertices.Clear();
            edges.Clear();
            stack.Add((start, -1));
            while (stack.Count > 0)
            {
                var (at, by) = stack[^1];
                if (TryTake(at, out var edge, out var to))
                {
                    stack.Add((to, edge));
                    continue;
                }

                stack.RemoveAt(stack.Count - 1);
                vertices.Add(at);
                edges.Add(by);
            }

            edges.RemoveAt(edges.Count - 1); // The start was not led to by an edge.
            vertices.Reverse();
            edges.Reverse();
            Cut(vertices, edges, trails);
        }

        return trails;

        void Link(int vertex, int end)
        {
            nextVirtual[end] = firstVirtual[vertex];
            firstVirtual[vertex] = end;
        }

        // Real edges first, in insertion order.
        bool TryTake(int at, out int edge, out int to)
        {
            for (; cursor[at] < topology.Offsets[at + 1]; cursor[at]++)
            {
                edge = topology.EdgeIds[cursor[at]];
                if (!used[edge])
                {
                    used[edge] = true;
                    to = topology.Neighbors[cursor[at]];
                    return true;
                }
            }

            edge = -1;
            for (; firstVirtual[at] >= 0; firstVirtual[at] = nextVirtual[firstVirtual[at]])
            {
                var end = firstVirtual[at];
                if (!usedVirtual[end / 2])
                {
                    usedVirtual[end / 2] = true;
                    to = end % 2 == 0 ? virtualTargets[end / 2] : virtualSources[end / 2];
                    return true;
                }
            }

            to = -1;
            return false;
        }
    }

    /// <summary>
    /// Cuts a circuit at its virtual edges (-1). Edge <c>i</c> leads from vertex <c>i</c> to vertex <c>i + 1</c>, and the
    /// last vertex is the first one again, so the piece that runs over the end of the lists goes on at their start.
    /// </summary>
    private static void Cut(List<int> vertices, List<int> edges, List<(int[] VertexIds, int[] EdgeIds)> trails)
    {
        var length = edges.Count;
        var first = edges.IndexOf(-1);
        if (first < 0)
        {
            trails.Add(([.. vertices], [.. edges]));
            return;
        }

        var from = first + 1;
        for (var i = from; i <= first + length; i++)
        {
            if (edges[i % length] >= 0)
            {
                continue;
            }

            var trailVertices = new int[i - from + 1];
            var trailEdges = new int[i - from];
            for (var k = 0; k < trailVertices.Length; k++)
            {
                trailVertices[k] = vertices[(from + k) % length];
                if (k < trailEdges.Length)
                {
                    trailEdges[k] = edges[(from + k) % length];
                }
            }

            trails.Add((trailVertices, trailEdges));
            from = i + 1;
        }
    }

    /// <summary>
    /// Edges that give every vertex an even degree (undirected: they pair the odd vertices of a component), or as many
    /// incoming as outgoing edges (directed: from a vertex where trails end to one where trails start).
    /// </summary>
    private static (List<int> Sources, List<int> Targets) VirtualEdges<TVertex, TEdge>(Topology<TVertex, TEdge> topology, List<int[]> components)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        // Undirected: the degree. Directed: how many more edges leave the vertex than enter it.
        var balance = new int[topology.VertexCount];
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            balance[topology.Sources[e]]++;
            balance[topology.Targets[e]] += topology.IsUndirected ? 1 : -1;
        }

        var (sources, targets) = (new List<int>(), new List<int>());
        foreach (var component in components)
        {
            foreach (var v in component)
            {
                if (topology.IsUndirected)
                {
                    if (balance[v] % 2 != 0)
                    {
                        (targets.Count == sources.Count ? targets : sources).Add(v);
                    }

                    continue;
                }

                for (var i = Math.Abs(balance[v]); i > 0; i--)
                {
                    (balance[v] > 0 ? targets : sources).Add(v);
                }
            }
        }

        return (sources, targets);
    }
}
