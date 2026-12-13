using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Transitive closure and transitive reduction of directed graphs.
/// </summary>
/// <remarks>
/// Both build a new graph that the caller owns, with the vertices of the original graph in insertion order and its
/// vertex comparer. Both keep one bit per pair of vertices (of components, for the closure), so they need
/// O(V² / 8) bytes of memory.
/// </remarks>
public static class TransitiveExtensions
{
    /// <summary>
    /// Builds the transitive closure: a graph with an edge from <c>u</c> to <c>v</c> for every path of at least one
    /// edge from <c>u</c> to <c>v</c>.
    /// </summary>
    /// <remarks>
    /// A vertex on a cycle reaches itself, so it gets a self-loop. Edges come out grouped by source in vertex insertion
    /// order, and by target in vertex insertion order within a source. Runs in O(V · E / 64 + V²) on the condensation of
    /// the graph into strongly connected components.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>A new graph with one <see cref="Edge{TVertex}"/> for every reachable pair.</returns>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static DirectedAdjacencyGraph<TVertex, Edge<TVertex>> TransitiveClosure<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (sources, targets, _) = CondensationCore.Closure(topology, cancellationToken);
        var closure = WithVertices<TVertex, TEdge, Edge<TVertex>>(topology, sources.Count);
        var vertices = topology.Vertices;
        for (var i = 0; i < sources.Count; i++)
        {
            closure.AddEdge(new Edge<TVertex>(vertices[sources[i]], vertices[targets[i]]));
        }

        return closure;
    }

    /// <summary>
    /// Builds the transitive closure: a graph with an edge from <c>u</c> to <c>v</c> for every path of at least one
    /// edge from <c>u</c> to <c>v</c>, keeping the edges of the original graph.
    /// </summary>
    /// <remarks>
    /// Where the original graph has an edge from <c>u</c> to <c>v</c>, the closure holds that edge object (the first
    /// one, when there are parallel edges); for every other reachable pair it holds an edge made by
    /// <paramref name="edgeFactory"/>. A vertex on a cycle reaches itself, so it gets a self-loop. Edges come out
    /// grouped by source in vertex insertion order, and by target in vertex insertion order within a source. Runs in
    /// O(V · E / 64 + V²) on the condensation of the graph into strongly connected components.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="edgeFactory">Creates the edge from a source to a target for a pair the original graph does not join directly.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>A new graph with one edge for every reachable pair.</returns>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static DirectedAdjacencyGraph<TVertex, TEdge> TransitiveClosure<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, TVertex, TEdge> edgeFactory,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(edgeFactory);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (sources, targets, edgeIds) = CondensationCore.Closure(topology, cancellationToken);
        var closure = WithVertices<TVertex, TEdge, TEdge>(topology, sources.Count);
        var vertices = topology.Vertices;
        for (var i = 0; i < sources.Count; i++)
        {
            closure.AddEdge(edgeIds[i] >= 0
                ? topology.Edges[edgeIds[i]]
                : edgeFactory(vertices[sources[i]], vertices[targets[i]]));
        }

        return closure;
    }

    /// <summary>
    /// Builds the transitive reduction of a directed acyclic graph: the fewest edges of the original graph that keep
    /// every vertex reaching the same vertices.
    /// </summary>
    /// <remarks>
    /// An edge from <c>u</c> to <c>v</c> is left out when another path leads from <c>u</c> to <c>v</c>, and of parallel
    /// edges only the first is kept. For an acyclic graph the result is unique. A graph with a cycle has no unique
    /// reduction among its subgraphs, so it is rejected; reduce
    /// <see cref="CondensationExtensions.Condensation{TVertex, TEdge}(IReadOnlyDirectedGraph{TVertex, TEdge})"/>'s
    /// graph instead. Edges keep their insertion order. Runs in O(V · E / 64 + E log E).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph; must be acyclic.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>A new graph with every vertex and the edges of the reduction, as the original edge objects.</returns>
    /// <exception cref="InvalidOperationException">The graph has a cycle, a self-loop included.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static DirectedAdjacencyGraph<TVertex, TEdge> TransitiveReduction<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var kept = CondensationCore.Reduction(topology, cancellationToken)
            ?? throw new InvalidOperationException("The transitive reduction requires an acyclic directed graph.");
        var reduction = WithVertices<TVertex, TEdge, TEdge>(topology, kept.Count);
        foreach (var edgeId in kept)
        {
            reduction.AddEdge(topology.Edges[edgeId]);
        }

        return reduction;
    }

    private static DirectedAdjacencyGraph<TVertex, TResultEdge> WithVertices<TVertex, TEdge, TResultEdge>(
        Topology<TVertex, TEdge> topology, int edgeCapacity)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TResultEdge : IEdge<TVertex>
    {
        var graph = new DirectedAdjacencyGraph<TVertex, TResultEdge>(topology.VertexCount, edgeCapacity, topology.Comparer);
        for (var v = 0; v < topology.VertexCount; v++)
        {
            graph.AddVertex(topology.Vertices[v]);
        }

        return graph;
    }
}
