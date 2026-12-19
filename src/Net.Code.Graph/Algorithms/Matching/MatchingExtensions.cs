using Net.Code.Graph.Algorithms.Matching;
using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Matching algorithms for undirected graphs.
/// </summary>
public static class MatchingExtensions
{
    /// <summary>
    /// Computes a greedy maximal matching: edges are taken in insertion order whenever both endpoints are still free.
    /// Self-loops are never taken. Runs in O(|V| + |E|).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Matching result.</returns>
    public static MatchingResult<TVertex, TEdge> GreedyMaximalMatching<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (edgeIds, vertexIds) = MatchingCore.GreedyMaximal(topology);
        var edges = new TEdge[edgeIds.Count];
        for (var i = 0; i < edges.Length; i++)
        {
            edges[i] = topology.Edges[edgeIds[i]];
        }

        var vertices = new TVertex[vertexIds.Count];
        for (var i = 0; i < vertices.Length; i++)
        {
            vertices[i] = topology.Vertices[vertexIds[i]];
        }

        return new MatchingResult<TVertex, TEdge>(edges, vertices, vertexCover: null);
    }

    /// <summary>
    /// Computes a maximum bipartite matching using the Hopcroft-Karp algorithm.
    /// </summary>
    /// <remarks>
    /// <paramref name="isLeftPartition"/> is called once per vertex, in insertion order. Matched edges are reported in
    /// the insertion order of their left vertex. The search uses no recursion.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="isLeftPartition">
    /// Predicate that returns <see langword="true"/> for vertices in the left partition.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the search between phases.</param>
    /// <returns>Matching result.</returns>
    /// <exception cref="ArgumentException">An edge has both endpoints in the same partition.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static MatchingResult<TVertex, TEdge> HopcroftKarpMaximumBipartiteMatching<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, bool> isLeftPartition,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(isLeftPartition);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var isLeft = new bool[topology.VertexCount];
        for (var v = 0; v < isLeft.Length; v++)
        {
            isLeft[v] = isLeftPartition(topology.Vertices[v]);
        }

        var pairEdge = MatchingCore.HopcroftKarp(topology, isLeft, cancellationToken);
        var edges = new List<TEdge>();
        var vertices = new List<TVertex>();
        for (var v = 0; v < pairEdge.Length; v++)
        {
            if (pairEdge[v] < 0)
            {
                continue;
            }

            var e = pairEdge[v];
            edges.Add(topology.Edges[e]);
            vertices.Add(topology.Vertices[v]);
            vertices.Add(topology.Vertices[topology.Opposite(e, v)]);
        }

        var cover = MatchingCore.KonigCover(topology, isLeft, pairEdge);
        return new MatchingResult<TVertex, TEdge>(edges, vertices, StructureCore.ToVertices(topology, cover, cover.Length));
    }

    /// <summary>
    /// Checks a matching against <paramref name="graph"/> in O(V + E).
    /// </summary>
    /// <remarks>
    /// It checks that the matched edges are edges of the graph and that no two of them share a vertex, which makes the
    /// matching <see cref="CertificateClaim.Feasible"/>. When the result has a
    /// <see cref="MatchingResult{TVertex, TEdge}.VertexCover"/> (Hopcroft-Karp sets one), it also checks that the cover
    /// touches every edge of the graph and has as many vertices as the matching has edges: no matching can then be
    /// larger, and the claim is <see cref="CertificateClaim.Optimal"/>.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="result">The matching to check.</param>
    /// <param name="graph">The graph to check against.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> or <paramref name="graph"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of the result.</exception>
    public static VerificationResult<TVertex, TEdge> Verify<TVertex, TEdge>(
        this MatchingResult<TVertex, TEdge> result,
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(result);
        return MatchingChecker.CheckMatching(result, CheckGraph<TVertex, TEdge>.Of(graph));
    }
}
