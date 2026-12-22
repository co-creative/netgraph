using Net.Code.Graph.Algorithms.SpanningTrees;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Spanning trees drawn at random from all spanning trees of a graph, by Wilson's algorithm (cycle popping).
/// </summary>
/// <remarks>
/// Every spanning tree is equally likely, or, with weights, has a probability proportional to the product of the
/// weights of its edges. Shuffling the edges and running Kruskal's algorithm does not give that: it prefers some trees.
/// The algorithm walks at random from every vertex until it meets the tree, and drops the loops it made on the way. The
/// expected time is about that of a random walk between two vertices: close to O(V + E) on well-connected graphs, up to
/// O(V · E) on others, and more when weights differ by orders of magnitude. With a seed, the tree is the same on every
/// run and every machine.
/// </remarks>
public static class RandomSpanningTreeExtensions
{
    /// <summary>
    /// Draws a random spanning tree of every connected component of an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative), called once per edge; every edge weighs 1 when left out. An edge of weight 0 is never chosen, as if it were not in the graph.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different forest on every call.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The forest.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A weight is negative or not finite, or the weights at a vertex add up to infinity.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static RandomSpanningForestResult<TVertex, TEdge> RandomSpanningForest<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph, Func<TEdge, double>? weight = null, int? seed = null, CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        return ToResult(topology, RandomTreeCore.Forest(topology, weight, seed, cancellationToken));
    }

    /// <summary>
    /// Draws a random spanning tree of a directed graph in which the edges lead from every vertex to the root.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="root">The vertex every other vertex must reach.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative), called once per edge; every edge weighs 1 when left out. An edge of weight 0 is never chosen, as if it were not in the graph.</param>
    /// <param name="seed">The seed of the random numbers, or <see langword="null"/> for a different tree on every call.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The tree: one outgoing edge for every vertex except the root.</returns>
    /// <exception cref="ArgumentException"><paramref name="root"/> is not in the graph.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A weight is negative or not finite, or the weights at a vertex add up to infinity.</exception>
    /// <exception cref="InvalidOperationException">A vertex cannot reach <paramref name="root"/>, so there is no such tree.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static RandomSpanningForestResult<TVertex, TEdge> RandomSpanningTree<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex root, Func<TEdge, double>? weight = null, int? seed = null, CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var rootId = topology.GetRequiredId(root, nameof(root));
        return ToResult(topology, RandomTreeCore.TreeTo(topology, rootId, weight, seed, cancellationToken));
    }

    private static RandomSpanningForestResult<TVertex, TEdge> ToResult<TVertex, TEdge>(Topology<TVertex, TEdge> topology, List<int> edgeIds)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var edges = new TEdge[edgeIds.Count];
        for (var i = 0; i < edges.Length; i++)
        {
            edges[i] = topology.Edges[edgeIds[i]];
        }

        return new RandomSpanningForestResult<TVertex, TEdge>(edges, topology.VertexCount);
    }
}
