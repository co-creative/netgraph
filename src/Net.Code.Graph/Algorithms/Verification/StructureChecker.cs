using Net.Code.Graph.Algorithms.Structure;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>Checks topological orders, directed cycles and component partitions, each in O(V + E).</summary>
internal static class StructureChecker
{
    /// <summary>
    /// Checks a topological sort: for an acyclic result, that the order lists every vertex once and every edge goes
    /// forward (claim <see cref="CertificateClaim.Optimal"/>); for a cyclic one, that the cycle is a closed walk along
    /// edges (claim <see cref="CertificateClaim.Witnessed"/>).
    /// </summary>
    public static VerificationResult<TVertex, TEdge> CheckTopologicalSort<TVertex, TEdge>(
        TopologicalSortResult<TVertex> result, CheckGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var violations = new Violations<TVertex, TEdge>();
        if (result.HasCycle)
        {
            CheckCycle(result.Cycle, graph, violations);
            return violations.ToResult(CertificateClaim.Witnessed);
        }

        var position = new int[graph.VertexCount];
        position.AsSpan().Fill(-1);
        for (var i = 0; i < result.Order.Count; i++)
        {
            var vertex = result.Order[i];
            var id = graph.RequireId(vertex);
            if (position[id] >= 0)
            {
                violations.Add(CertificateViolationKind.Partition, $"The order lists '{vertex}' twice.", [vertex], []);
            }
            else
            {
                position[id] = i;
            }
        }

        AddMissing(graph, position, "The order does not list", violations);
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (s, t) = (graph.Sources[e], graph.Targets[e]);
            if (position[s] >= 0 && position[t] >= 0 && position[s] >= position[t])
            {
                violations.Add(
                    CertificateViolationKind.BackwardEdge,
                    $"The edge {graph.Vertices[s]} -> {graph.Vertices[t]} does not go forward in the order.",
                    [graph.Vertices[s], graph.Vertices[t]],
                    [graph.Edges[e]]);
            }
        }

        return violations.ToResult(CertificateClaim.Optimal);
    }

    /// <summary>
    /// Checks components: they partition the vertices, each one is connected (strongly, for
    /// <see cref="ComponentKind.Strong"/>), and they are maximal: no edge joins two weak components, and the
    /// condensation of strong components is acyclic. Claim <see cref="CertificateClaim.Optimal"/>.
    /// </summary>
    public static VerificationResult<TVertex, TEdge> CheckComponents<TVertex, TEdge>(
        ConnectedComponentsResult<TVertex> result, CheckGraph<TVertex, TEdge> graph, ComponentKind kind)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var violations = new Violations<TVertex, TEdge>();
        var componentOf = new int[graph.VertexCount];
        componentOf.AsSpan().Fill(-1);
        for (var c = 0; c < result.Components.Count; c++)
        {
            foreach (var vertex in result.Components[c])
            {
                var id = graph.RequireId(vertex);
                if (componentOf[id] >= 0)
                {
                    violations.Add(CertificateViolationKind.Partition, $"'{vertex}' is in components {componentOf[id]} and {c}.", [vertex], []);
                }
                else
                {
                    componentOf[id] = c;
                }
            }
        }

        AddMissing(graph, componentOf, "No component contains", violations);
        if (!violations.IsEmpty)
        {
            return violations.ToResult(CertificateClaim.Optimal);
        }

        var strong = kind == ComponentKind.Strong;
        var undirected = graph.IsUndirected || !strong;
        var mark = new int[graph.VertexCount];
        mark.AsSpan().Fill(-1);
        var queue = new int[graph.VertexCount];
        for (var c = 0; c < result.Components.Count; c++)
        {
            var members = result.Components[c];
            if (members.Count == 0)
            {
                violations.Add(CertificateViolationKind.Partition, $"Component {c} is empty.", [], []);
                continue;
            }

            var root = graph.RequireId(members[0]);
            CheckReachesAll(graph, root, c, members, componentOf, mark, queue, forward: true, undirected, violations);
            if (strong && !graph.IsUndirected)
            {
                CheckReachesAll(graph, root, c, members, componentOf, mark, queue, forward: false, undirected: false, violations);
            }
        }

        if (strong && !graph.IsUndirected)
        {
            CheckCondensationAcyclic(result, graph, componentOf, violations);
        }
        else
        {
            for (var e = 0; e < graph.EdgeCount; e++)
            {
                var (s, t) = (graph.Sources[e], graph.Targets[e]);
                if (componentOf[s] != componentOf[t])
                {
                    violations.Add(
                        CertificateViolationKind.NotMaximal,
                        $"The edge between '{graph.Vertices[s]}' and '{graph.Vertices[t]}' joins components {componentOf[s]} and {componentOf[t]}.",
                        [graph.Vertices[s], graph.Vertices[t]],
                        [graph.Edges[e]]);
                }
            }
        }

        return violations.ToResult(CertificateClaim.Optimal);
    }

    /// <summary>Checks that consecutive vertices of <paramref name="cycle"/>, and its last and first, are joined by edges.</summary>
    private static void CheckCycle<TVertex, TEdge>(IReadOnlyList<TVertex> cycle, CheckGraph<TVertex, TEdge> graph, Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        if (cycle.Count == 0)
        {
            violations.Add(CertificateViolationKind.NotACycle, "A cycle is reported, but no cycle is given.", [], []);
            return;
        }

        var ids = cycle.Select(graph.RequireId).ToArray();
        for (var i = 0; i < ids.Length; i++)
        {
            var (from, to) = (ids[i], ids[(i + 1) % ids.Length]);
            var joined = false;
            var adjacency = graph.Out;
            for (var slot = adjacency.Offsets[from]; slot < adjacency.Offsets[from + 1] && !joined; slot++)
            {
                joined = adjacency.Neighbors[slot] == to;
            }

            if (!joined)
            {
                violations.Add(
                    CertificateViolationKind.NotACycle,
                    $"The cycle goes from '{cycle[i]}' to '{cycle[(i + 1) % ids.Length]}', but no edge joins them.",
                    [cycle[i], cycle[(i + 1) % ids.Length]],
                    []);
            }
        }
    }

    private static void AddMissing<TVertex, TEdge>(CheckGraph<TVertex, TEdge> graph, int[] assigned, string message, Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        for (var v = 0; v < graph.VertexCount; v++)
        {
            if (assigned[v] < 0)
            {
                violations.Add(CertificateViolationKind.Partition, $"{message} '{graph.Vertices[v]}'.", [graph.Vertices[v]], []);
            }
        }
    }

    /// <summary>Searches from <paramref name="root"/> inside component <paramref name="component"/> and reports members it misses.</summary>
    private static void CheckReachesAll<TVertex, TEdge>(
        CheckGraph<TVertex, TEdge> graph,
        int root,
        int component,
        IReadOnlyList<TVertex> members,
        int[] componentOf,
        int[] mark,
        int[] queue,
        bool forward,
        bool undirected,
        Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        // Marks are component * 2 (+1 for the backward search), so they never need clearing.
        var stamp = (component * 2) + (forward ? 0 : 1);
        int head = 0, tail = 0;
        mark[root] = stamp;
        queue[tail++] = root;
        while (head < tail)
        {
            var u = queue[head++];
            Visit(forward ? graph.Out : graph.In, u);
            if (undirected && !graph.IsUndirected)
            {
                Visit(forward ? graph.In : graph.Out, u);
            }
        }

        if (tail == members.Count)
        {
            return;
        }

        var missed = members.Where(vertex => mark[graph.RequireId(vertex)] != stamp).ToArray();
        var how = undirected ? "connected to" : forward ? "reachable from" : "able to reach";
        violations.Add(
            CertificateViolationKind.NotConnected,
            $"In component {component}, {string.Join(", ", missed.Select(vertex => $"'{vertex}'"))} {(missed.Length == 1 ? "is" : "are")} not {how} '{members[0]}' inside the component.",
            [members[0], .. missed],
            []);

        void Visit(CheckGraph<TVertex, TEdge>.Adjacency adjacency, int u)
        {
            for (var slot = adjacency.Offsets[u]; slot < adjacency.Offsets[u + 1]; slot++)
            {
                var v = adjacency.Neighbors[slot];
                if (componentOf[v] == component && mark[v] != stamp)
                {
                    mark[v] = stamp;
                    queue[tail++] = v;
                }
            }
        }
    }

    /// <summary>Kahn's algorithm on the components: any component left over lies on a cycle of components.</summary>
    private static void CheckCondensationAcyclic<TVertex, TEdge>(
        ConnectedComponentsResult<TVertex> result, CheckGraph<TVertex, TEdge> graph, int[] componentOf, Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var count = result.Components.Count;
        var inDegree = new int[count];
        var offsets = new int[count + 1];
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (a, b) = (componentOf[graph.Sources[e]], componentOf[graph.Targets[e]]);
            if (a != b)
            {
                offsets[a + 1]++;
                inDegree[b]++;
            }
        }

        for (var c = 0; c < count; c++)
        {
            offsets[c + 1] += offsets[c];
        }

        var successors = new int[offsets[count]];
        var fill = offsets[..count];
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (a, b) = (componentOf[graph.Sources[e]], componentOf[graph.Targets[e]]);
            if (a != b)
            {
                successors[fill[a]++] = b;
            }
        }

        var queue = new int[count];
        int head = 0, tail = 0;
        for (var c = 0; c < count; c++)
        {
            if (inDegree[c] == 0)
            {
                queue[tail++] = c;
            }
        }

        while (head < tail)
        {
            var c = queue[head++];
            for (var slot = offsets[c]; slot < offsets[c + 1]; slot++)
            {
                if (--inDegree[successors[slot]] == 0)
                {
                    queue[tail++] = successors[slot];
                }
            }
        }

        if (tail < count)
        {
            var onCycle = Enumerable.Range(0, count).Where(c => inDegree[c] > 0).Select(c => result.Components[c][0]).ToArray();
            violations.Add(
                CertificateViolationKind.NotMaximal,
                $"The components of {string.Join(", ", onCycle.Select(vertex => $"'{vertex}'"))} lie on or behind a cycle of components, so the components are not maximal.",
                onCycle,
                []);
        }
    }
}
