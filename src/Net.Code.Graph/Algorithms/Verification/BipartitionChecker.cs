using Net.Code.Graph.Algorithms.Structure;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>Checks a bipartition or its odd-cycle witness in O(V + E).</summary>
internal static class BipartitionChecker
{
    /// <summary>
    /// Checks that the sides partition the vertices with every edge between them (claim
    /// <see cref="CertificateClaim.Optimal"/>), or that the odd cycle is a closed walk of odd length along edges (claim
    /// <see cref="CertificateClaim.Witnessed"/>).
    /// </summary>
    public static VerificationResult<TVertex, TEdge> Check<TVertex, TEdge>(BipartitionResult<TVertex> result, CheckGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var violations = new Violations<TVertex, TEdge>();
        return result.IsBipartite
            ? CheckSides(result, graph, violations)
            : CheckOddCycle(result.OddCycle, graph, violations);
    }

    private static VerificationResult<TVertex, TEdge> CheckSides<TVertex, TEdge>(
        BipartitionResult<TVertex> result, CheckGraph<TVertex, TEdge> graph, Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var side = new sbyte[graph.VertexCount];
        Assign(result.Left, 1);
        Assign(result.Right, -1);
        for (var v = 0; v < graph.VertexCount; v++)
        {
            if (side[v] == 0)
            {
                violations.Add(CertificateViolationKind.Partition, $"'{graph.Vertices[v]}' is on neither side.", [graph.Vertices[v]], []);
            }
        }

        if (!violations.IsEmpty)
        {
            return violations.ToResult(CertificateClaim.Optimal);
        }

        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (s, t) = (graph.Sources[e], graph.Targets[e]);
            if (side[s] == side[t])
            {
                violations.Add(
                    CertificateViolationKind.SameSide,
                    $"The edge {graph.Vertices[s]} - {graph.Vertices[t]} joins two vertices of the {(side[s] > 0 ? "left" : "right")} side.",
                    [graph.Vertices[s], graph.Vertices[t]],
                    [graph.Edges[e]]);
            }
        }

        return violations.ToResult(CertificateClaim.Optimal);

        void Assign(IReadOnlyList<TVertex> vertices, sbyte value)
        {
            foreach (var vertex in vertices)
            {
                var id = graph.RequireId(vertex);
                if (side[id] != 0)
                {
                    violations.Add(CertificateViolationKind.Partition, $"'{vertex}' is listed twice.", [vertex], []);
                }

                side[id] = value;
            }
        }
    }

    private static VerificationResult<TVertex, TEdge> CheckOddCycle<TVertex, TEdge>(
        IReadOnlyList<TVertex> cycle, CheckGraph<TVertex, TEdge> graph, Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        if (cycle.Count % 2 == 0)
        {
            violations.Add(
                CertificateViolationKind.CycleProperty,
                cycle.Count == 0 ? "The graph is reported not bipartite, but no odd cycle is given." : $"The cycle has {cycle.Count} vertices, an even number.",
                [.. cycle],
                []);
        }

        var ids = cycle.Select(graph.RequireId).ToArray();
        var adjacency = graph.Out;
        for (var i = 0; i < ids.Length; i++)
        {
            var (from, to) = (ids[i], ids[(i + 1) % ids.Length]);
            var joined = false;
            for (var slot = adjacency.Offsets[from]; slot < adjacency.Offsets[from + 1] && !joined; slot++)
            {
                joined = adjacency.Neighbors[slot] == to;
            }

            if (!joined)
            {
                violations.Add(
                    CertificateViolationKind.NotACycle,
                    $"The cycle goes from '{graph.Vertices[from]}' to '{graph.Vertices[to]}', but no edge joins them.",
                    [graph.Vertices[from], graph.Vertices[to]],
                    []);
            }
        }

        return violations.ToResult(CertificateClaim.Witnessed);
    }
}
