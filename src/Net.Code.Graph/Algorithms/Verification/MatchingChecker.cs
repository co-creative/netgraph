using Net.Code.Graph.Algorithms.Coloring;
using Net.Code.Graph.Algorithms.Matching;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>Checks matchings (with an optional König cover) and colorings, each in O(V + E).</summary>
internal static class MatchingChecker
{
    /// <summary>
    /// Checks that matched edges are graph edges that share no vertex (claim <see cref="CertificateClaim.Feasible"/>),
    /// and, when the result has a vertex cover, that the cover touches every edge and has as many vertices as the
    /// matching has edges (claim <see cref="CertificateClaim.Optimal"/>).
    /// </summary>
    public static VerificationResult<TVertex, TEdge> CheckMatching<TVertex, TEdge>(MatchingResult<TVertex, TEdge> result, CheckGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var violations = new Violations<TVertex, TEdge>();
        var matchedBy = new int[graph.VertexCount];
        matchedBy.AsSpan().Fill(-1);
        for (var i = 0; i < result.Edges.Count; i++)
        {
            var edge = result.Edges[i];
            var (s, t) = (graph.RequireId(edge.Source), graph.RequireId(edge.Target));
            if (!graph.ContainsEdge(edge))
            {
                violations.Add(CertificateViolationKind.MissingEdge, $"The matched edge {edge.Source} - {edge.Target} is not in the graph.", [edge.Source, edge.Target], [edge]);
            }

            Take(s, i);
            if (t != s)
            {
                Take(t, i);
            }
            else
            {
                violations.Add(CertificateViolationKind.SharedVertex, $"The matched edge {edge.Source} - {edge.Target} is a self-loop.", [edge.Source], [edge]);
            }
        }

        if (result.VertexCover is not { } cover)
        {
            return violations.ToResult(CertificateClaim.Feasible);
        }

        var inCover = new bool[graph.VertexCount];
        foreach (var vertex in cover)
        {
            var id = graph.RequireId(vertex);
            if (inCover[id])
            {
                violations.Add(CertificateViolationKind.Cover, $"The cover lists '{vertex}' twice.", [vertex], []);
            }

            inCover[id] = true;
        }

        for (var e = 0; e < graph.EdgeCount; e++)
        {
            if (!inCover[graph.Sources[e]] && !inCover[graph.Targets[e]])
            {
                var (s, t) = (graph.Vertices[graph.Sources[e]], graph.Vertices[graph.Targets[e]]);
                violations.Add(CertificateViolationKind.Cover, $"The cover misses the edge {s} - {t}.", [s, t], [graph.Edges[e]]);
            }
        }

        if (cover.Count != result.Size)
        {
            violations.Add(CertificateViolationKind.Cover, $"The cover has {cover.Count} vertices, but the matching has {result.Size} edges.", [], []);
        }

        return violations.ToResult(CertificateClaim.Optimal);

        void Take(int vertex, int edge)
        {
            if (matchedBy[vertex] >= 0)
            {
                violations.Add(
                    CertificateViolationKind.SharedVertex,
                    $"The matched edges {matchedBy[vertex]} and {edge} share '{graph.Vertices[vertex]}'.",
                    [graph.Vertices[vertex]],
                    [result.Edges[matchedBy[vertex]], result.Edges[edge]]);
            }
            else
            {
                matchedBy[vertex] = edge;
            }
        }
    }

    /// <summary>
    /// Checks that every vertex has a color between 0 and the color count and that adjacent vertices differ. Claim
    /// <see cref="CertificateClaim.Feasible"/>: a proper coloring is not proved to use the fewest colors.
    /// </summary>
    public static VerificationResult<TVertex, TEdge> CheckColoring<TVertex, TEdge>(GraphColoringResult<TVertex> result, CheckGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        CheckColoring(result.Colors, result.ColorCount, clique: null, graph);

    /// <summary>
    /// Checks a coloring as above, and that the vertices of <paramref name="clique"/> are different and all adjacent. A
    /// clique with as many vertices as there are colors proves the coloring <see cref="CertificateClaim.Optimal"/>.
    /// </summary>
    public static VerificationResult<TVertex, TEdge> CheckColoring<TVertex, TEdge>(
        IReadOnlyDictionary<TVertex, int> colorOf, int colorCount, IReadOnlyList<TVertex>? clique, CheckGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var violations = new Violations<TVertex, TEdge>();
        CheckClique(clique ?? [], graph, violations);
        foreach (var vertex in colorOf.Keys)
        {
            graph.RequireId(vertex);
        }

        var colors = new int[graph.VertexCount];
        for (var v = 0; v < graph.VertexCount; v++)
        {
            var vertex = graph.Vertices[v];
            if (!colorOf.TryGetValue(vertex, out colors[v]) || colors[v] < 0 || colors[v] >= colorCount)
            {
                colors[v] = -1;
                violations.Add(CertificateViolationKind.Coloring, $"'{vertex}' has no color between 0 and {colorCount - 1}.", [vertex], []);
            }
        }

        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var (s, t) = (graph.Sources[e], graph.Targets[e]);
            if (colors[s] >= 0 && colors[s] == colors[t])
            {
                violations.Add(
                    CertificateViolationKind.Coloring,
                    $"The adjacent vertices '{graph.Vertices[s]}' and '{graph.Vertices[t]}' both have color {colors[s]}.",
                    [graph.Vertices[s], graph.Vertices[t]],
                    [graph.Edges[e]]);
            }
        }

        return violations.ToResult(clique?.Count == colorCount ? CertificateClaim.Optimal : CertificateClaim.Feasible);
    }

    private static void CheckClique<TVertex, TEdge>(IReadOnlyList<TVertex> clique, CheckGraph<TVertex, TEdge> graph, Violations<TVertex, TEdge> violations)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var ids = clique.Select(graph.RequireId).ToArray();
        for (var i = 0; i < ids.Length; i++)
        {
            var neighbors = graph.Out.Neighbors.AsSpan(graph.Out.Offsets[ids[i]]..graph.Out.Offsets[ids[i] + 1]);
            for (var j = i + 1; j < ids.Length; j++)
            {
                if (ids[i] == ids[j] || !neighbors.Contains(ids[j]))
                {
                    violations.Add(
                        CertificateViolationKind.Coloring,
                        $"The clique lists '{clique[i]}' and '{clique[j]}', which are not two adjacent vertices.",
                        [clique[i], clique[j]],
                        []);
                }
            }
        }
    }
}
