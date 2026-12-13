using Net.Code.Graph.Algorithms.Partitioning;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Splitting an undirected graph into two halves with few edges between them.
/// </summary>
public static class PartitioningExtensions
{
    /// <summary>
    /// Splits the vertices into two halves of equal size, or sizes that differ by one, with a small number of edges
    /// between them, using the Kernighan–Lin heuristic.
    /// </summary>
    /// <remarks>
    /// The result is a heuristic answer, not necessarily the smallest cut: finding that is NP-hard. Each edge counts 1.
    /// See <see cref="KernighanLinBisection{TVertex, TEdge}(IReadOnlyUndirectedGraph{TVertex, TEdge}, Func{TEdge, double}, int?, CancellationToken)"/>
    /// for how the halves are found and what it costs.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="seed">The seed of the starting split, or <see langword="null"/> to start from the first half of the vertices in insertion order.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The two halves and the number of edges between them.</returns>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static BisectionResult<TVertex> KernighanLinBisection<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        int? seed = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Compute(Topology<TVertex, TEdge>.Of(graph), static _ => 1d, seed, cancellationToken);
    }

    /// <summary>
    /// Splits the vertices into two halves of equal size, or sizes that differ by one, with a small total weight of
    /// edges between them, using the Kernighan–Lin heuristic.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The result is a heuristic answer, not necessarily the smallest cut: finding that is NP-hard. The method starts
    /// from a split, the first half of the vertices in insertion order or a split shuffled by <paramref name="seed"/>,
    /// and improves it in passes. A pass swaps pairs of vertices across the halves, always the pair that lowers the cut
    /// most (or raises it least), locks them, and in the end keeps the run of swaps that lowered the cut most. Passes
    /// repeat until one gains nothing. The same seed gives the same halves on every run and every machine; trying a few
    /// seeds and keeping the smallest cut often helps. Self-loops never cross the cut and are ignored.
    /// </para>
    /// <para>
    /// A step of a pass scans the free vertices of each half in order of their gain and stops as soon as no pair can
    /// beat the best one found, so a pass usually takes O(V² log V) time, and O(V³) in the worst case. The number of
    /// passes is usually small.
    /// </para>
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="seed">The seed of the starting split, or <see langword="null"/> to start from the first half of the vertices in insertion order.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The two halves and the total weight of the edges between them.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A weight is negative or not finite.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static BisectionResult<TVertex> KernighanLinBisection<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        int? seed = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);
        return Compute(Topology<TVertex, TEdge>.Of(graph), weight, seed, cancellationToken);
    }

    private static BisectionResult<TVertex> Compute<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, Func<TEdge, double> weight, int? seed, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var weights = new double[topology.EdgeCount];
        for (var e = 0; e < weights.Length; e++)
        {
            var w = weight(topology.Edges[e]);
            if (!double.IsFinite(w) || w < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(weight), w, "Every weight must be finite and non-negative.");
            }

            weights[e] = w;
        }

        var inFirst = PartitionCore.KernighanLin(topology, weights, seed, cancellationToken);
        var first = new List<TVertex>();
        var second = new List<TVertex>();
        for (var v = 0; v < inFirst.Length; v++)
        {
            (inFirst[v] ? first : second).Add(topology.Vertices[v]);
        }

        var cut = 0d;
        for (var e = 0; e < weights.Length; e++)
        {
            if (inFirst[topology.Sources[e]] != inFirst[topology.Targets[e]])
            {
                cut += weights[e];
            }
        }

        return new BisectionResult<TVertex>(
            [.. first],
            [.. second],
            cut,
            vertex => topology.TryGetId(vertex, out var id) ? (inFirst[id] ? 0 : 1) : -1);
    }
}
