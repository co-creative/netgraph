using Net.Code.Graph.Algorithms.Ranking;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Ranking and centrality algorithms.
/// </summary>
public static class RankingExtensions
{
    /// <summary>
    /// Computes PageRank scores for a directed graph.
    /// </summary>
    /// <remarks>
    /// A vertex without out-edges shares its score evenly with every vertex. On a machine with more than one processor,
    /// large graphs split each iteration over the processors; the scores are the same either way.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">PageRank options.</param>
    /// <param name="cancellationToken">A token that cancels the computation between iterations.</param>
    /// <returns>PageRank result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An option is out of range.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static PageRankResult<TVertex> PageRank<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        PageRankOptions<TVertex>? options = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return PageRank(Topology<TVertex, TEdge>.Of(graph), options, cancellationToken);
    }

    /// <summary>
    /// Computes PageRank scores for an undirected graph, where every edge links both ways.
    /// </summary>
    /// <remarks>
    /// On a machine with more than one processor, large graphs split each iteration over the processors; the scores are
    /// the same either way.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">PageRank options.</param>
    /// <param name="cancellationToken">A token that cancels the computation between iterations.</param>
    /// <returns>PageRank result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An option is out of range.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static PageRankResult<TVertex> PageRank<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        PageRankOptions<TVertex>? options = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return PageRank(Topology<TVertex, TEdge>.Of(graph), options, cancellationToken);
    }

    /// <summary>
    /// Computes closeness and betweenness centrality for a directed graph.
    /// </summary>
    /// <remarks>
    /// Runs one breadth-first search per vertex, in parallel from a measured size on a machine with more than one
    /// processor; the values are the same either way.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>Centrality metrics result.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static CentralityMetricsResult<TVertex> CentralityMetrics<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return CentralityMetrics(Topology<TVertex, TEdge>.Of(graph), cancellationToken);
    }

    /// <summary>
    /// Computes closeness and betweenness centrality for an undirected graph.
    /// </summary>
    /// <remarks>
    /// Runs one breadth-first search per vertex, in parallel from a measured size on a machine with more than one
    /// processor; the values are the same either way. Betweenness counts each pair of endpoints once.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>Centrality metrics result.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public static CentralityMetricsResult<TVertex> CentralityMetrics<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return CentralityMetrics(Topology<TVertex, TEdge>.Of(graph), cancellationToken);
    }

    /// <summary>PageRank with the parallel path chosen by size; tests pass <paramref name="parallel"/> directly.</summary>
    internal static PageRankResult<TVertex> PageRank<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        PageRankOptions<TVertex>? options,
        CancellationToken cancellationToken,
        bool? parallel = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var damping = options?.DampingFactor ?? 0.85d;
        if (!(damping >= 0d && damping <= 1d)) // also rejects NaN
        {
            throw new ArgumentOutOfRangeException(nameof(options), "PageRank damping factor must be between 0 and 1.");
        }

        var maxIterations = options?.MaxIterations ?? 1000;
        if (maxIterations <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "PageRank max iterations must be positive.");
        }

        var tolerance = options?.Tolerance ?? 1e-8d;
        if (!(tolerance > 0d && double.IsFinite(tolerance)))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "PageRank tolerance must be a positive finite number.");
        }

        var n = topology.VertexCount;
        if (n == 0)
        {
            return new PageRankResult<TVertex>(new Dictionary<TVertex, double>(topology.Comparer), iterationCount: 0, converged: true);
        }

        var (rank, iterationCount, converged) = RankingCore.PageRank(
            topology,
            damping,
            maxIterations,
            tolerance,
            parallel ?? (n + topology.EdgeCount >= RankingCore.PageRankParallelThreshold && Environment.ProcessorCount > 1),
            cancellationToken);
        return new PageRankResult<TVertex>(ToDictionary(topology, rank), iterationCount, converged);
    }

    /// <summary>Centrality with the parallel path chosen by size; tests pass <paramref name="parallel"/> directly.</summary>
    internal static CentralityMetricsResult<TVertex> CentralityMetrics<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        CancellationToken cancellationToken,
        bool? parallel = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var (closeness, betweenness) = RankingCore.Centrality(
            topology,
            parallel ?? (topology.VertexCount >= RankingCore.CentralityParallelThreshold && Environment.ProcessorCount > 1),
            cancellationToken);
        return new CentralityMetricsResult<TVertex>(ToDictionary(topology, closeness), ToDictionary(topology, betweenness));
    }

    private static Dictionary<TVertex, double> ToDictionary<TVertex, TEdge>(Topology<TVertex, TEdge> topology, double[] values)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var byVertex = new Dictionary<TVertex, double>(topology.VertexCount, topology.Comparer);
        for (var v = 0; v < topology.VertexCount; v++)
        {
            byVertex.Add(topology.Vertices[v], values[v]);
        }

        return byVertex;
    }
}
