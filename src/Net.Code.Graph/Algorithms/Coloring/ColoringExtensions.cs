using Net.Code.Graph.Algorithms.Coloring;
using Net.Code.Graph.Algorithms.Exact;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Coloring algorithms for undirected graphs.
/// </summary>
public static class ColoringExtensions
{
    /// <summary>
    /// Computes a deterministic greedy vertex coloring: vertices are colored in insertion order, each with the smallest
    /// color that none of its already colored neighbors has. Runs in O(|V| + |E|).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Coloring result.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the graph contains a self-loop.
    /// </exception>
    public static GraphColoringResult<TVertex> GreedyColoring<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (colors, colorCount) = ColoringCore.Greedy(topology);
        return new GraphColoringResult<TVertex>(ByVertex(topology, colors), colorCount);
    }
    /// <summary>
    /// Finds a coloring with the fewest colors, or the best one it can find within the limits.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Finding the fewest colors is NP-hard: the search, a branch and bound that colors the most constrained vertex next
    /// (DSATUR), takes exponential time in the worst case. Graphs in which a large clique needs as many colors as the
    /// whole graph, which is common in scheduling, are usually quick; dense random graphs become slow from a few dozen
    /// vertices on. Set limits in <paramref name="options"/> when the size is not known in advance. When a limit stops the
    /// search, <see cref="ExactColoringResult{TVertex}.LowerBound"/> tells how many colors are needed at least.
    /// </para>
    /// <para>
    /// The search starts from a heuristic coloring that is computed whatever the limits are, in O((V + E) log V), and
    /// never has more colors than <see cref="GreedyColoring{TVertex, TEdge}"/> gives.
    /// </para>
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">The limits of the search; without them it runs until the coloring is proved to be best.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>The best coloring, and a lower bound on the number of colors.</returns>
    /// <exception cref="InvalidOperationException">The graph contains a self-loop.</exception>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    public static ExactColoringResult<TVertex> MinimumColoring<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        ExactSearchOptions? options = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var budget = new SearchBudget(options, cancellationToken);
        var (greedy, _) = ColoringCore.Greedy(topology);
        var (colors, colorCount, lowerBound, clique) = ExactColoringCore.Minimum(CliqueCore.SimpleNeighbors(topology), greedy, budget);
        return new ExactColoringResult<TVertex>(
            ByVertex(topology, colors), colorCount, lowerBound, StructureCore.ToVertices(topology, clique, clique.Length));
    }

    private static Dictionary<TVertex, int> ByVertex<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int[] colors)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var colorByVertex = new Dictionary<TVertex, int>(topology.VertexCount, topology.Comparer);
        for (var v = 0; v < topology.VertexCount; v++)
        {
            colorByVertex.Add(topology.Vertices[v], colors[v]);
        }

        return colorByVertex;
    }
}
