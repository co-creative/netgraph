using Net.Code.Graph.Algorithms.Condensation;
using Net.Code.Graph.Algorithms.Eulerian;
using Net.Code.Graph.Algorithms.Isomorphism;
using Net.Code.Graph.Algorithms.Structure;
using Net.Code.Graph.Algorithms.Trees;

namespace Net.Code.Graph;

/// <summary>
/// Structure-analysis algorithms for a graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class StructureAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _graph;

    internal StructureAlgorithmsFacade(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes a topological order.
    /// </summary>
    /// <returns>Topological sort result.</returns>
    public TopologicalSortResult<TVertex> TopologicalSort() =>
        _graph.TopologicalSort();

    /// <summary>
    /// Computes weakly connected components.
    /// </summary>
    /// <returns>Connected components result.</returns>
    public ConnectedComponentsResult<TVertex> WeaklyConnectedComponents() =>
        _graph.WeaklyConnectedComponents();

    /// <summary>
    /// Computes strongly connected components.
    /// </summary>
    /// <returns>Connected components result.</returns>
    public ConnectedComponentsResult<TVertex> StronglyConnectedComponents() =>
        _graph.StronglyConnectedComponents();

    /// <summary>
    /// Condenses every strongly connected component into one vertex.
    /// </summary>
    /// <returns>The components and the condensed graph.</returns>
    public CondensationResult<TVertex, TEdge> Condensation() =>
        _graph.Condensation();

    /// <summary>
    /// Builds the transitive closure, with an <see cref="Edge{TVertex}"/> for every pair joined by a path.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>A new graph.</returns>
    public DirectedAdjacencyGraph<TVertex, Edge<TVertex>> TransitiveClosure(CancellationToken cancellationToken = default) =>
        _graph.TransitiveClosure(cancellationToken);

    /// <summary>
    /// Builds the transitive closure, keeping the original edges and creating the others with a factory.
    /// </summary>
    /// <param name="edgeFactory">Creates the edge for a pair the graph does not join directly.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>A new graph.</returns>
    public DirectedAdjacencyGraph<TVertex, TEdge> TransitiveClosure(
        Func<TVertex, TVertex, TEdge> edgeFactory,
        CancellationToken cancellationToken = default) =>
        _graph.TransitiveClosure(edgeFactory, cancellationToken);

    /// <summary>
    /// Builds the transitive reduction of an acyclic graph.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>A new graph with the edges of the reduction.</returns>
    public DirectedAdjacencyGraph<TVertex, TEdge> TransitiveReduction(CancellationToken cancellationToken = default) =>
        _graph.TransitiveReduction(cancellationToken);

    /// <summary>
    /// Finds whether an Eulerian trail or circuit exists, and builds one when it does.
    /// </summary>
    /// <returns>Eulerian traversal result.</returns>
    public EulerianTraversalResult<TVertex, TEdge> EulerianTraversal() =>
        _graph.EulerianTraversal();

    /// <summary>
    /// Determines whether an Eulerian trail exists.
    /// </summary>
    /// <returns><see langword="true"/> when an Eulerian trail exists.</returns>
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
        IReadOnlyDirectedGraph<TVertex, TOtherEdge> other,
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
        IReadOnlyDirectedGraph<TVertex, TOtherEdge> other,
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
        IReadOnlyDirectedGraph<TVertex, TPatternEdge> pattern,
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
    /// Condenses every strongly or weakly connected component into one vertex.
    /// </summary>
    /// <param name="kind">Which components to condense.</param>
    /// <returns>The components and the condensed graph.</returns>
    public CondensationResult<TVertex, TEdge> Condensation(ComponentKind kind) =>
        _graph.Condensation(kind);

    /// <summary>
    /// Builds a graph of the kept vertices, with one edge for every path between them that passes only hidden vertices.
    /// </summary>
    /// <param name="keep">Whether a vertex stays.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>A new graph of the kept vertices.</returns>
    public DirectedAdjacencyGraph<TVertex, MergedEdge<TVertex, TEdge>> MergePaths(Predicate<TVertex> keep, CancellationToken cancellationToken = default) =>
        _graph.MergePaths(keep, cancellationToken);

    /// <summary>
    /// Covers the graph with the fewest trails that together use every edge exactly once.
    /// </summary>
    /// <returns>The trails.</returns>
    public EulerianTrailCoverResult<TVertex, TEdge> EulerianTrailCover() =>
        _graph.EulerianTrailCover();
}
