using Net.Code.Graph.Algorithms.Coloring;
using Net.Code.Graph.Algorithms.Exact;

namespace Net.Code.Graph;

/// <summary>
/// Coloring algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedColoringAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedColoringAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes a deterministic greedy coloring.
    /// </summary>
    /// <returns>Coloring result.</returns>
    public GraphColoringResult<TVertex> Greedy() =>
        _graph.GreedyColoring();

    /// <summary>
    /// Finds a coloring with the fewest colors, or the best one it can find within the limits.
    /// </summary>
    /// <param name="options">The limits of the search; without them it runs until the coloring is proved to be best.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>The best coloring, and a lower bound on the number of colors.</returns>
    public ExactColoringResult<TVertex> Minimum(ExactSearchOptions? options = null, CancellationToken cancellationToken = default) =>
        _graph.MinimumColoring(options, cancellationToken);
}
