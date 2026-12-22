using Net.Code.Graph.Algorithms.Eulerian;
using Net.Code.Graph.Algorithms.Isomorphism;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Trees;

namespace Net.Code.Graph;

/// <summary>
/// Structure-analysis algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedStructureAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedStructureAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Finds the connected components: maximal groups of vertices joined by a path.
    /// </summary>
    /// <returns>The components.</returns>
    public ConnectedComponentsResult<TVertex> ConnectedComponents() =>
        _graph.ConnectedComponents();

    /// <summary>
    /// Computes articulation points and bridges.
    /// </summary>
    /// <returns>Connectivity analysis result.</returns>
    public UndirectedConnectivityResult<TVertex, TEdge> AnalyzeConnectivity() =>
        _graph.AnalyzeConnectivity();

    /// <summary>
    /// Computes articulation points.
    /// </summary>
    /// <returns>Articulation points.</returns>
    public IReadOnlyList<TVertex> ArticulationPoints() =>
        _graph.ArticulationPoints();

    /// <summary>
    /// Computes bridges.
    /// </summary>
    /// <returns>Bridge edges.</returns>
    public IReadOnlyList<TEdge> Bridges() =>
        _graph.Bridges();

    /// <summary>
    /// Computes Eulerian traversal details.
    /// </summary>
    /// <returns>Eulerian traversal result.</returns>
    public EulerianTraversalResult<TVertex, TEdge> EulerianTraversal() =>
        _graph.EulerianTraversal();

    /// <summary>
    /// Determines whether an Eulerian path exists.
    /// </summary>
    /// <returns><see langword="true"/> when an Eulerian path exists.</returns>
    public bool HasEulerianPath() =>
        _graph.HasEulerianPath();

    /// <summary>
    /// Determines whether an Eulerian circuit exists.
    /// </summary>
    /// <returns><see langword="true"/> when an Eulerian circuit exists.</returns>
    public bool HasEulerianCircuit() =>
        _graph.HasEulerianCircuit();
    /// <summary>
    /// Determines whether this graph is isomorphic to another graph.
    /// </summary>
    /// <typeparam name="TOtherEdge">The edge type of the other graph.</typeparam>
    /// <param name="other">The other graph.</param>
    /// <param name="vertexMatch">Optional predicate that a vertex of this graph and its image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that an edge of this graph and its image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns><see langword="true"/> when the graphs are isomorphic; otherwise <see langword="false"/>.</returns>
    public bool IsIsomorphicTo<TOtherEdge>(
        IReadOnlyUndirectedGraph<TVertex, TOtherEdge> other,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TEdge, TOtherEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TOtherEdge : IEdge<TVertex> =>
        _graph.IsIsomorphicTo(other, vertexMatch, edgeMatch, cancellationToken);

    /// <summary>
    /// Finds a vertex mapping that shows this graph is isomorphic to another graph.
    /// </summary>
    /// <typeparam name="TOtherEdge">The edge type of the other graph.</typeparam>
    /// <param name="other">The other graph.</param>
    /// <param name="vertexMatch">Optional predicate that a vertex of this graph and its image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that an edge of this graph and its image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>Isomorphism result.</returns>
    public IsomorphismResult<TVertex> FindIsomorphism<TOtherEdge>(
        IReadOnlyUndirectedGraph<TVertex, TOtherEdge> other,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TEdge, TOtherEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TOtherEdge : IEdge<TVertex> =>
        _graph.FindIsomorphism(other, vertexMatch, edgeMatch, cancellationToken);

    /// <summary>
    /// Finds every occurrence of a pattern as an induced subgraph of this graph.
    /// </summary>
    /// <typeparam name="TPatternEdge">The edge type of the pattern.</typeparam>
    /// <param name="pattern">The pattern to look for.</param>
    /// <param name="vertexMatch">Optional predicate that a pattern vertex and its image must satisfy.</param>
    /// <param name="edgeMatch">Optional predicate that a pattern edge and its image must satisfy.</param>
    /// <param name="cancellationToken">A token that cancels the search while the sequence is enumerated.</param>
    /// <returns>A lazily evaluated sequence of mappings from pattern vertices to vertices of this graph.</returns>
    public IEnumerable<IReadOnlyDictionary<TVertex, TVertex>> FindSubgraphIsomorphisms<TPatternEdge>(
        IReadOnlyUndirectedGraph<TVertex, TPatternEdge> pattern,
        Func<TVertex, TVertex, bool>? vertexMatch = null,
        Func<TPatternEdge, TEdge, bool>? edgeMatch = null,
        CancellationToken cancellationToken = default)
        where TPatternEdge : IEdge<TVertex> =>
        _graph.FindSubgraphIsomorphisms(pattern, vertexMatch, edgeMatch, cancellationToken);

    /// <summary>
    /// Finds the lowest common ancestor of every pair in the tree below a root (Tarjan's offline algorithm).
    /// </summary>
    /// <param name="root">The root of the tree.</param>
    /// <param name="pairs">The pairs of vertices.</param>
    /// <returns>The lowest common ancestor of each pair.</returns>
    public LowestCommonAncestorsResult<TVertex> LowestCommonAncestors(TVertex root, IEnumerable<(TVertex First, TVertex Second)> pairs) =>
        _graph.LowestCommonAncestors(root, pairs);

    /// <summary>
    /// Covers the graph with the fewest trails that together use every edge exactly once.
    /// </summary>
    /// <returns>The trails.</returns>
    public EulerianTrailCoverResult<TVertex, TEdge> EulerianTrailCover() =>
        _graph.EulerianTrailCover();
}
