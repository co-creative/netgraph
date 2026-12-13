using Net.Code.Graph.Algorithms.Isomorphism;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Graph isomorphism and induced subgraph isomorphism (VF2) for directed and undirected graphs.
/// </summary>
/// <remarks>
/// <para>
/// Two graphs are isomorphic when a one-to-one mapping between their vertices carries every edge onto an edge.
/// Parallel edges count: the number of edges between each pair of vertices (and the number of self-loops on each
/// vertex) must be equal under the mapping. Directed graphs are compared with edge direction.
/// </para>
/// <para>
/// Both graphs use the same vertex type but may use different edge types. The optional
/// <c>vertexMatch</c> predicate receives a vertex of the first graph (or pattern) and its candidate image;
/// <c>edgeMatch</c> receives an edge of the first graph (or pattern) and a candidate edge of the second graph (or
/// host). Between parallel edges, the edges must pair up one-to-one under <c>edgeMatch</c>.
/// </para>
/// <para>
/// The search is exponential in the worst case. Cheap invariants (vertex count, edge count, sorted degree sequence)
/// rule out most non-isomorphic pairs before it starts, and the VF2 look-ahead rules prune it on typical graphs.
/// </para>
/// </remarks>
public static class IsomorphismExtensions
{
    /// <summary>
    /// Determines whether two directed graphs are isomorphic.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type of the first graph.</typeparam>
    /// <typeparam name="TOtherEdge">The edge type of the second graph.</typeparam>
    /// <param name="graph">The first graph.</param>
    /// <param name="other">The second graph.</param>
    /// <param name="vertexMatch">Optional predicate that a vertex of <paramref name="graph"/> and its image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that an edge of <paramref name="graph"/> and its image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns><see langword="true"/> when the graphs are isomorphic; otherwise <see langword="false"/>.</returns>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    public static bool IsIsomorphicTo<TVertex, TEdge, TOtherEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IReadOnlyDirectedGraph<TVertex, TOtherEdge> other,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TEdge, TOtherEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TOtherEdge : IEdge<TVertex> =>
        graph.FindIsomorphism(other, vertexMatch, edgeMatch, cancellationToken).IsIsomorphic;

    /// <summary>
    /// Determines whether two undirected graphs are isomorphic.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type of the first graph.</typeparam>
    /// <typeparam name="TOtherEdge">The edge type of the second graph.</typeparam>
    /// <param name="graph">The first graph.</param>
    /// <param name="other">The second graph.</param>
    /// <param name="vertexMatch">Optional predicate that a vertex of <paramref name="graph"/> and its image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that an edge of <paramref name="graph"/> and its image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns><see langword="true"/> when the graphs are isomorphic; otherwise <see langword="false"/>.</returns>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    public static bool IsIsomorphicTo<TVertex, TEdge, TOtherEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IReadOnlyUndirectedGraph<TVertex, TOtherEdge> other,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TEdge, TOtherEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TOtherEdge : IEdge<TVertex> =>
        graph.FindIsomorphism(other, vertexMatch, edgeMatch, cancellationToken).IsIsomorphic;

    /// <summary>
    /// Finds a mapping that shows two directed graphs are isomorphic.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type of the first graph.</typeparam>
    /// <typeparam name="TOtherEdge">The edge type of the second graph.</typeparam>
    /// <param name="graph">The first graph.</param>
    /// <param name="other">The second graph.</param>
    /// <param name="vertexMatch">Optional predicate that a vertex of <paramref name="graph"/> and its image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that an edge of <paramref name="graph"/> and its image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>
    /// The result; when the graphs are isomorphic, <see cref="IsomorphismResult{TVertex}.Mapping"/> maps every vertex
    /// of <paramref name="graph"/> to a vertex of <paramref name="other"/>. The first mapping found is returned and is
    /// the same on every run.
    /// </returns>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    public static IsomorphismResult<TVertex> FindIsomorphism<TVertex, TEdge, TOtherEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IReadOnlyDirectedGraph<TVertex, TOtherEdge> other,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TEdge, TOtherEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TOtherEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(other);
        return new IsomorphismResult<TVertex>(IsomorphismCore.FindIsomorphism(
            Topology<TVertex, TEdge>.Of(graph), Topology<TVertex, TOtherEdge>.Of(other), vertexMatch, edgeMatch, cancellationToken));
    }

    /// <summary>
    /// Finds a mapping that shows two undirected graphs are isomorphic.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type of the first graph.</typeparam>
    /// <typeparam name="TOtherEdge">The edge type of the second graph.</typeparam>
    /// <param name="graph">The first graph.</param>
    /// <param name="other">The second graph.</param>
    /// <param name="vertexMatch">Optional predicate that a vertex of <paramref name="graph"/> and its image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that an edge of <paramref name="graph"/> and its image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>
    /// The result; when the graphs are isomorphic, <see cref="IsomorphismResult{TVertex}.Mapping"/> maps every vertex
    /// of <paramref name="graph"/> to a vertex of <paramref name="other"/>. The first mapping found is returned and is
    /// the same on every run.
    /// </returns>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    public static IsomorphismResult<TVertex> FindIsomorphism<TVertex, TEdge, TOtherEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IReadOnlyUndirectedGraph<TVertex, TOtherEdge> other,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TEdge, TOtherEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TOtherEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(other);
        return new IsomorphismResult<TVertex>(IsomorphismCore.FindIsomorphism(
            Topology<TVertex, TEdge>.Of(graph), Topology<TVertex, TOtherEdge>.Of(other), vertexMatch, edgeMatch, cancellationToken));
    }

    /// <summary>
    /// Finds every occurrence of a pattern as an induced subgraph of a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type of the host graph.</typeparam>
    /// <typeparam name="TPatternEdge">The edge type of the pattern.</typeparam>
    /// <param name="graph">The host graph to search in.</param>
    /// <param name="pattern">The pattern to look for.</param>
    /// <param name="vertexMatch">Optional predicate that a pattern vertex and its host image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that a pattern edge and its host image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search while the sequence is enumerated.</param>
    /// <returns>
    /// A lazily evaluated sequence of one-to-one mappings from the pattern's vertices to host vertices such that,
    /// for every pair of pattern vertices, the number of edges from one to the other equals the number of edges
    /// between their images (zero included, so the host has no extra edges among the matched vertices). Each
    /// symmetry of the pattern gives a separate mapping. The order is the same on every run; an empty pattern yields
    /// one empty mapping.
    /// </returns>
    /// <exception cref="OperationCanceledException">The search was cancelled during enumeration.</exception>
    public static IEnumerable<IReadOnlyDictionary<TVertex, TVertex>> FindSubgraphIsomorphisms<TVertex, TEdge, TPatternEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        IReadOnlyDirectedGraph<TVertex, TPatternEdge> pattern,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TPatternEdge, TEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TPatternEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(pattern);
        return IsomorphismCore.EnumerateSubgraphIsomorphisms(
            Topology<TVertex, TPatternEdge>.Of(pattern), Topology<TVertex, TEdge>.Of(graph), vertexMatch, edgeMatch, cancellationToken);
    }

    /// <summary>
    /// Finds every occurrence of a pattern as an induced subgraph of an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type of the host graph.</typeparam>
    /// <typeparam name="TPatternEdge">The edge type of the pattern.</typeparam>
    /// <param name="graph">The host graph to search in.</param>
    /// <param name="pattern">The pattern to look for.</param>
    /// <param name="vertexMatch">Optional predicate that a pattern vertex and its host image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that a pattern edge and its host image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search while the sequence is enumerated.</param>
    /// <returns>
    /// A lazily evaluated sequence of one-to-one mappings from the pattern's vertices to host vertices such that,
    /// for every pair of pattern vertices, the number of edges between them equals the number of edges between their
    /// images (zero included, so the host has no extra edges among the matched vertices). Each symmetry of the
    /// pattern gives a separate mapping. The order is the same on every run; an empty pattern yields one empty mapping.
    /// </returns>
    /// <exception cref="OperationCanceledException">The search was cancelled during enumeration.</exception>
    public static IEnumerable<IReadOnlyDictionary<TVertex, TVertex>> FindSubgraphIsomorphisms<TVertex, TEdge, TPatternEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IReadOnlyUndirectedGraph<TVertex, TPatternEdge> pattern,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TPatternEdge, TEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TPatternEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(pattern);
        return IsomorphismCore.EnumerateSubgraphIsomorphisms(
            Topology<TVertex, TPatternEdge>.Of(pattern), Topology<TVertex, TEdge>.Of(graph), vertexMatch, edgeMatch, cancellationToken);
    }
}
