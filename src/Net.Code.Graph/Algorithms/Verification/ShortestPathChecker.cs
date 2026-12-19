using System.Numerics;
using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>
/// Checks single-source shortest-path certificates (distances and parent edges) and negative-cycle witnesses.
/// </summary>
internal static class ShortestPathChecker
{
    /// <summary>
    /// Checks the distances and parent edges of <paramref name="result"/> over its reached vertices F, in O(V + E):
    /// the source distance is zero; every reached vertex but the source has a tight parent edge from a reached vertex,
    /// and its parent chain leads to the source; every edge between reached vertices satisfies
    /// d(v) &lt;= d(u) + w. When an edge leaves F (an early stop), all weights must be non-negative and every such edge
    /// must satisfy d(u) + w &gt;= max over F of d; with <paramref name="allowEarlyStop"/> false, any edge leaving F is a
    /// violation.
    /// </summary>
    public static VerificationResult<TVertex, TEdge> Check<TVertex, TEdge, TCost>(
        ShortestPathResult<TVertex, TEdge, TCost> result,
        CheckGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight,
        double tolerance,
        bool allowEarlyStop)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(weight);
        CostTolerance.Validate(tolerance, nameof(tolerance));
        var compare = new CostTolerance<TCost>(tolerance);
        var violations = new Violations<TVertex, TEdge>();

        var n = graph.VertexCount;
        var source = graph.RequireId(result.Source);
        var reached = new bool[n];
        var distance = new TCost[n];
        foreach (var (vertex, d) in result.Distances)
        {
            var id = graph.RequireId(vertex);
            reached[id] = true;
            distance[id] = d;
        }

        if (!reached[source] || !compare.AreEqual(distance[source], TCost.Zero))
        {
            violations.Add(
                CertificateViolationKind.SourceDistance,
                $"The source '{result.Source}' has distance {(reached[source] ? distance[source] : "none")}, not 0.",
                [result.Source],
                []);
        }

        var parent = CheckParents(result, graph, weight, compare, reached, distance, source, violations);
        CheckParentChains(graph, parent, reached, source, violations);
        CheckEdges(graph, weight, compare, reached, distance, allowEarlyStop, violations);
        return violations.ToResult(CertificateClaim.Optimal);
    }

    /// <summary>
    /// Checks that <paramref name="cycle"/> is a closed walk along edges of the graph with negative total weight. An
    /// empty list is a violation: there is nothing that witnesses the cycle.
    /// </summary>
    public static VerificationResult<TVertex, TEdge> CheckNegativeCycle<TVertex, TEdge, TCost>(
        IReadOnlyList<TEdge> cycle,
        CheckGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight,
        double tolerance)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(weight);
        CostTolerance.Validate(tolerance, nameof(tolerance));
        var compare = new CostTolerance<TCost>(tolerance);
        var violations = new Violations<TVertex, TEdge>();
        if (cycle.Count == 0)
        {
            violations.Add(CertificateViolationKind.NotACycle, "A negative cycle is reported, but no cycle is given.", [], []);
            return violations.ToResult(CertificateClaim.Witnessed);
        }

        var total = TCost.Zero;
        for (var i = 0; i < cycle.Count; i++)
        {
            var edge = cycle[i];
            var next = cycle[(i + 1) % cycle.Count];
            graph.RequireId(edge.Source);
            graph.RequireId(edge.Target);
            if (!graph.ContainsEdge(edge))
            {
                violations.Add(CertificateViolationKind.MissingEdge, $"The cycle edge {edge.Source} -> {edge.Target} is not in the graph.", [edge.Source, edge.Target], [edge]);
            }

            if (!graph.Comparer.Equals(edge.Target, next.Source))
            {
                violations.Add(
                    CertificateViolationKind.NotACycle,
                    $"The cycle edge {edge.Source} -> {edge.Target} is followed by an edge that starts at '{next.Source}'.",
                    [edge.Target, next.Source],
                    [edge, next]);
            }

            if (!CostTolerance.TryAdd(total, weight(edge), out total))
            {
                violations.Add(CertificateViolationKind.Overflow, "The cycle's total weight overflows the cost type.", [], [.. cycle]);
                return violations.ToResult(CertificateClaim.Witnessed);
            }
        }

        if (compare.LessOrEqual(TCost.Zero, total))
        {
            violations.Add(CertificateViolationKind.CycleProperty, $"The cycle weighs {total}, which is not negative.", [], [.. cycle]);
        }

        return violations.ToResult(CertificateClaim.Witnessed);
    }

    /// <summary>
    /// Checks all-pairs distances without a negative cycle in O(V * E + V² * L), L the longest reported path: for every
    /// source s, d(s, s) is zero, every edge u -> v with d(s, u) defined has d(s, v) defined and at most d(s, u) + w
    /// (so no path is shorter), and every reported distance is the cost of a reported path along edges of the graph (so
    /// it is achieved).
    /// </summary>
    public static VerificationResult<TVertex, TEdge> CheckAllPairs<TVertex, TEdge, TCost>(
        AllPairsShortestPathResult<TVertex, TEdge, TCost> result,
        CheckGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight,
        double tolerance)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(weight);
        CostTolerance.Validate(tolerance, nameof(tolerance));
        var compare = new CostTolerance<TCost>(tolerance);
        var violations = new Violations<TVertex, TEdge>();
        foreach (var vertex in result.Vertices)
        {
            graph.RequireId(vertex);
        }

        var weights = new TCost[graph.EdgeCount];
        for (var e = 0; e < weights.Length; e++)
        {
            weights[e] = weight(graph.Edges[e]);
        }

        var n = graph.VertexCount;
        var reached = new bool[n];
        var distance = new TCost[n];
        foreach (var source in result.Vertices)
        {
            Array.Clear(reached);
            foreach (var (vertex, d) in result.Distances[source])
            {
                var id = graph.RequireId(vertex);
                reached[id] = true;
                distance[id] = d;
            }

            var s = graph.RequireId(source);
            if (!reached[s] || !compare.AreEqual(distance[s], TCost.Zero))
            {
                violations.Add(CertificateViolationKind.SourceDistance, $"The distance from '{source}' to itself is not 0.", [source], []);
            }

            for (var e = 0; e < graph.EdgeCount; e++)
            {
                var (u, v) = (graph.Sources[e], graph.Targets[e]);
                if (!reached[u])
                {
                    continue;
                }

                if (!CostTolerance.TryAdd(distance[u], weights[e], out var through))
                {
                    violations.Add(CertificateViolationKind.Overflow, $"d({source}, {graph.Vertices[u]}) + w overflows the cost type.", [source, graph.Vertices[u]], [graph.Edges[e]]);
                }
                else if (!reached[v])
                {
                    violations.Add(
                        CertificateViolationKind.EdgeConstraint,
                        $"'{graph.Vertices[v]}' is reachable from '{source}' over {graph.Vertices[u]} -> {graph.Vertices[v]}, but the result has no distance for it.",
                        [source, graph.Vertices[u], graph.Vertices[v]],
                        [graph.Edges[e]]);
                }
                else if (!compare.LessOrEqual(distance[v], through))
                {
                    violations.Add(
                        CertificateViolationKind.EdgeConstraint,
                        $"The edge {graph.Vertices[u]} -> {graph.Vertices[v]} gives a shorter distance from '{source}': {through} < {distance[v]}.",
                        [source, graph.Vertices[u], graph.Vertices[v]],
                        [graph.Edges[e]]);
                }
            }

            for (var t = 0; t < n; t++)
            {
                if (reached[t] && t != s)
                {
                    CheckReportedPath(result, graph, weight, compare, source, graph.Vertices[t], distance[t], violations);
                }
            }
        }

        return violations.ToResult(CertificateClaim.Optimal);
    }

    private static void CheckReportedPath<TVertex, TEdge, TCost>(
        AllPairsShortestPathResult<TVertex, TEdge, TCost> result,
        CheckGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight,
        CostTolerance<TCost> compare,
        TVertex source,
        TVertex target,
        TCost expected,
        Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        if (!result.TryGetPath(source, target, out var path))
        {
            violations.Add(CertificateViolationKind.MissingParent, $"The result has a distance from '{source}' to '{target}', but no path.", [source, target], []);
            return;
        }

        var cost = TCost.Zero;
        var at = source;
        foreach (var edge in path.Edges)
        {
            if (!graph.ContainsEdge(edge))
            {
                violations.Add(CertificateViolationKind.MissingEdge, $"The path from '{source}' to '{target}' uses an edge that is not in the graph.", [source, target], [edge]);
                return;
            }

            if (!graph.Comparer.Equals(edge.Source, at) || !CostTolerance.TryAdd(cost, weight(edge), out cost))
            {
                violations.Add(CertificateViolationKind.MissingParent, $"The path from '{source}' to '{target}' is not a walk along its edges.", [source, target], [edge]);
                return;
            }

            at = edge.Target;
        }

        if (!graph.Comparer.Equals(at, target) || !compare.AreEqual(cost, expected))
        {
            violations.Add(
                CertificateViolationKind.ParentNotTight,
                $"The path from '{source}' to '{target}' costs {cost}, not the reported distance {expected}.",
                [source, target],
                [.. path.Edges]);
        }
    }

    private static int[] CheckParents<TVertex, TEdge, TCost>(
        ShortestPathResult<TVertex, TEdge, TCost> result,
        CheckGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight,
        CostTolerance<TCost> compare,
        bool[] reached,
        TCost[] distance,
        int source,
        Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var parent = new int[graph.VertexCount];
        parent.AsSpan().Fill(-1);
        for (var v = 0; v < graph.VertexCount; v++)
        {
            if (!reached[v] || v == source)
            {
                continue;
            }

            var vertex = graph.Vertices[v];
            if (!result.TryGetParentEdge(vertex, out var edge))
            {
                violations.Add(CertificateViolationKind.MissingParent, $"The reached vertex '{vertex}' has no parent edge.", [vertex], []);
                continue;
            }

            int u;
            if (graph.Comparer.Equals(edge.Target, vertex))
            {
                u = graph.RequireId(edge.Source);
            }
            else if (graph.IsUndirected && graph.Comparer.Equals(edge.Source, vertex))
            {
                u = graph.RequireId(edge.Target);
            }
            else
            {
                violations.Add(CertificateViolationKind.MissingParent, $"The parent edge of '{vertex}' does not end at it.", [vertex], [edge]);
                continue;
            }

            if (!graph.ContainsEdge(edge))
            {
                violations.Add(CertificateViolationKind.MissingEdge, $"The parent edge of '{vertex}' is not in the graph.", [graph.Vertices[u], vertex], [edge]);
                continue;
            }

            if (!reached[u])
            {
                violations.Add(CertificateViolationKind.MissingParent, $"The parent '{graph.Vertices[u]}' of '{vertex}' was not reached.", [graph.Vertices[u], vertex], [edge]);
                continue;
            }

            parent[v] = u;
            var w = weight(edge);
            if (!CostTolerance.TryAdd(distance[u], w, out var through))
            {
                violations.Add(CertificateViolationKind.Overflow, $"d({graph.Vertices[u]}) + w overflows the cost type.", [graph.Vertices[u], vertex], [edge]);
            }
            else if (!compare.AreEqual(distance[v], through))
            {
                violations.Add(
                    CertificateViolationKind.ParentNotTight,
                    $"The parent edge {graph.Vertices[u]} -> {vertex} is not tight: d({vertex}) = {distance[v]}, but d({graph.Vertices[u]}) + w = {distance[u]} + {w} = {through}.",
                    [graph.Vertices[u], vertex],
                    [edge]);
            }
        }

        return parent;
    }

    private static void CheckParentChains<TVertex, TEdge>(
        CheckGraph<TVertex, TEdge> graph, int[] parent, bool[] reached, int source, Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        const byte Unknown = 0, OnWalk = 1, Settled = 2;
        var state = new byte[graph.VertexCount];
        var walk = new List<int>();
        for (var start = 0; start < graph.VertexCount; start++)
        {
            if (!reached[start] || state[start] != Unknown)
            {
                continue;
            }

            walk.Clear();
            var v = start;
            while (v >= 0 && v != source && state[v] == Unknown)
            {
                state[v] = OnWalk;
                walk.Add(v);
                v = parent[v];
            }

            if (v >= 0 && v != source && state[v] == OnWalk)
            {
                // The walk closed on itself: the stretch from v on is a parent cycle that never reaches the source.
                var cycle = walk[walk.IndexOf(v)..].Select(id => graph.Vertices[id]).ToArray();
                violations.Add(
                    CertificateViolationKind.DetachedParent,
                    $"The parent edges of {string.Join(", ", cycle.Select(vertex => $"'{vertex}'"))} form a cycle that does not reach the source.",
                    cycle,
                    []);
            }

            foreach (var id in walk)
            {
                state[id] = Settled;
            }
        }
    }

    private static void CheckEdges<TVertex, TEdge, TCost>(
        CheckGraph<TVertex, TEdge> graph,
        Func<TEdge, TCost> weight,
        CostTolerance<TCost> compare,
        bool[] reached,
        TCost[] distance,
        bool allowEarlyStop,
        Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var frontier = new List<(int Edge, int From, TCost Bound)>();
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (s, t) = (graph.Sources[e], graph.Targets[e]);
            if (!reached[s] && !(graph.IsUndirected && reached[t]))
            {
                continue;
            }

            var w = weight(graph.Edges[e]);
            CheckArc(e, s, t, w);
            if (graph.IsUndirected && s != t)
            {
                CheckArc(e, t, s, w);
            }
        }

        if (frontier.Count == 0)
        {
            return;
        }

        if (!allowEarlyStop)
        {
            foreach (var (e, from, _) in frontier)
            {
                var to = graph.Opposite(e, from);
                violations.Add(
                    CertificateViolationKind.Frontier,
                    $"The reached vertex '{graph.Vertices[from]}' has an edge to '{graph.Vertices[to]}', which the result does not reach.",
                    [graph.Vertices[from], graph.Vertices[to]],
                    [graph.Edges[e]]);
            }

            return;
        }

        // An early stop is proved only with non-negative weights, and when no path leaving F can be cheaper than the
        // farthest settled vertex.
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var w = weight(graph.Edges[e]);
            if (w < TCost.Zero)
            {
                violations.Add(
                    CertificateViolationKind.NegativeWeight,
                    $"The search stopped early, which is proved only with non-negative weights, but {graph.Vertices[graph.Sources[e]]} -> {graph.Vertices[graph.Targets[e]]} weighs {w}.",
                    [graph.Vertices[graph.Sources[e]], graph.Vertices[graph.Targets[e]]],
                    [graph.Edges[e]]);
            }
        }

        var farthest = TCost.Zero;
        for (var v = 0; v < graph.VertexCount; v++)
        {
            if (reached[v] && distance[v] > farthest)
            {
                farthest = distance[v];
            }
        }

        foreach (var (e, from, bound) in frontier)
        {
            if (!compare.LessOrEqual(farthest, bound))
            {
                var to = graph.Opposite(e, from);
                violations.Add(
                    CertificateViolationKind.Frontier,
                    $"The search stopped early, but the edge {graph.Vertices[from]} -> {graph.Vertices[to]} leaves the settled vertices at cost {bound}, below the farthest settled distance {farthest}, so a shorter path through '{graph.Vertices[to]}' is not ruled out.",
                    [graph.Vertices[from], graph.Vertices[to]],
                    [graph.Edges[e]]);
            }
        }

        void CheckArc(int e, int u, int v, TCost w)
        {
            if (!reached[u])
            {
                return;
            }

            if (!CostTolerance.TryAdd(distance[u], w, out var through))
            {
                violations.Add(CertificateViolationKind.Overflow, $"d({graph.Vertices[u]}) + w overflows the cost type.", [graph.Vertices[u], graph.Vertices[v]], [graph.Edges[e]]);
                return;
            }

            if (!reached[v])
            {
                frontier.Add((e, u, through));
            }
            else if (!compare.LessOrEqual(distance[v], through))
            {
                violations.Add(
                    CertificateViolationKind.EdgeConstraint,
                    $"The edge {graph.Vertices[u]} -> {graph.Vertices[v]} gives a shorter distance to '{graph.Vertices[v]}': d({graph.Vertices[u]}) + w = {distance[u]} + {w} = {through} < {distance[v]}.",
                    [graph.Vertices[u], graph.Vertices[v]],
                    [graph.Edges[e]]);
            }
        }
    }
}
