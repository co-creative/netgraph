using Net.Code.Graph.Algorithms.Isomorphism;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>Checks an isomorphism mapping in O(V + E) expected time.</summary>
internal static class IsomorphismChecker
{
    /// <summary>
    /// For an isomorphic result, checks that the mapping is a bijection from the vertices of <paramref name="graph"/>
    /// onto those of <paramref name="other"/> that carries the edges of each graph onto the edges of the other, with
    /// multiplicity (claim <see cref="CertificateClaim.Witnessed"/>). A "not isomorphic" answer has no short
    /// certificate: it is reported as not valid with claim <see cref="CertificateClaim.Unverifiable"/>.
    /// </summary>
    public static VerificationResult<TVertex, TEdge> Check<TVertex, TEdge, TOtherEdge>(
        IsomorphismResult<TVertex> result, CheckGraph<TVertex, TEdge> graph, CheckGraph<TVertex, TOtherEdge> other)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TOtherEdge : IEdge<TVertex>
    {
        var violations = new Violations<TVertex, TEdge>();
        if (!result.IsIsomorphic)
        {
            violations.Add(
                CertificateViolationKind.NoCertificate,
                "There is no short certificate for \"not isomorphic\"; the answer cannot be verified.",
                [],
                []);
            return violations.ToResult(CertificateClaim.Unverifiable);
        }

        var image = new int[graph.VertexCount];
        image.AsSpan().Fill(-1);
        var preimage = new int[other.VertexCount];
        preimage.AsSpan().Fill(-1);
        foreach (var (vertex, mapped) in result.Mapping)
        {
            var (v, w) = (graph.RequireId(vertex), other.RequireId(mapped));
            if (preimage[w] >= 0)
            {
                violations.Add(CertificateViolationKind.Mapping, $"'{graph.Vertices[preimage[w]]}' and '{vertex}' both map to '{mapped}'.", [graph.Vertices[preimage[w]], vertex], []);
            }

            image[v] = w;
            preimage[w] = v;
        }

        for (var v = 0; v < graph.VertexCount; v++)
        {
            if (image[v] < 0)
            {
                violations.Add(CertificateViolationKind.Mapping, $"'{graph.Vertices[v]}' is not mapped.", [graph.Vertices[v]], []);
            }
        }

        for (var w = 0; w < other.VertexCount; w++)
        {
            if (preimage[w] < 0)
            {
                violations.Add(CertificateViolationKind.Mapping, $"No vertex maps to '{other.Vertices[w]}'.", [other.Vertices[w]], []);
            }
        }

        if (!violations.IsEmpty)
        {
            return violations.ToResult(CertificateClaim.Witnessed);
        }

        // Count the mapped edges of the first graph up and the edges of the second down, per (ordered or unordered)
        // vertex pair of the second graph; any count left over is an edge that is not carried onto an edge.
        var undirected = graph.IsUndirected;
        var balance = new Dictionary<(int, int), int>();
        var example = new Dictionary<(int, int), int>();
        for (var e = 0; e < graph.EdgeCount; e++)
        {
            var key = Key(image[graph.Sources[e]], image[graph.Targets[e]], undirected);
            balance[key] = balance.GetValueOrDefault(key) + 1;
            example.TryAdd(key, e);
        }

        for (var e = 0; e < other.EdgeCount; e++)
        {
            var key = Key(other.Sources[e], other.Targets[e], undirected);
            balance[key] = balance.GetValueOrDefault(key) - 1;
        }

        foreach (var ((a, b), count) in balance)
        {
            if (count == 0)
            {
                continue;
            }

            var (x, y) = (graph.Vertices[preimage[a]], graph.Vertices[preimage[b]]);
            violations.Add(
                CertificateViolationKind.Mapping,
                count > 0
                    ? $"{count} edge(s) between '{x}' and '{y}' map onto missing edges between '{other.Vertices[a]}' and '{other.Vertices[b]}'."
                    : $"{-count} edge(s) between '{other.Vertices[a]}' and '{other.Vertices[b]}' have no preimage between '{x}' and '{y}'.",
                [x, y],
                example.TryGetValue((a, b), out var edge) ? [graph.Edges[edge]] : []);
        }

        return violations.ToResult(CertificateClaim.Witnessed);
    }

    private static (int, int) Key(int a, int b, bool undirected) => undirected && a > b ? (b, a) : (a, b);
}
