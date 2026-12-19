using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Result of the Bellman-Ford algorithm: shortest paths from a source, plus negative-cycle detection.
/// </summary>
/// <remarks>
/// When <see cref="HasNegativeCycle"/> is <see langword="true"/>, distances to vertices that a negative cycle can reach
/// are not well defined; the values reported are those after the last relaxation round, and a path query returns
/// <see langword="null"/> when following predecessors runs into the cycle.
/// </remarks>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
/// <typeparam name="TCost">The cost type.</typeparam>
public sealed class BellmanFordResult<TVertex, TEdge, TCost>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
    where TCost : struct, INumber<TCost>
{
    internal BellmanFordResult(
        ShortestPathResult<TVertex, TEdge, TCost> paths, IReadOnlyList<TVertex> negativeCycleVertices, TEdge[] negativeCycle)
    {
        Paths = paths;
        NegativeCycleVertices = ReadOnlyResults.List(negativeCycleVertices);
        NegativeCycle = ReadOnlyResults.List(negativeCycle);
    }

    /// <summary>Gets the shortest paths found.</summary>
    public ShortestPathResult<TVertex, TEdge, TCost> Paths { get; }

    /// <summary>Gets a value indicating whether a negative cycle is reachable from the source.</summary>
    public bool HasNegativeCycle => NegativeCycleVertices.Count > 0;

    /// <summary>Gets the endpoints of the edges that could still be relaxed after |V| - 1 rounds, in edge order.</summary>
    /// <remarks>
    /// These vertices are not a cycle: they include vertices behind a negative cycle. Use <see cref="NegativeCycle"/>
    /// for the edges of one negative cycle, in order.
    /// </remarks>
    public IReadOnlyList<TVertex> NegativeCycleVertices { get; }

    /// <summary>
    /// Gets the edges of one negative cycle reachable from the source, in cycle order: each edge's target is the next
    /// edge's source, and the last edge's target is the first edge's source. Empty when
    /// <see cref="HasNegativeCycle"/> is <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// This is the witness that the shortest paths are undefined. It is extracted only when a negative cycle is
    /// detected, in O(V * E).
    /// </remarks>
    public IReadOnlyList<TEdge> NegativeCycle { get; }

    /// <summary>Gets the source vertex.</summary>
    public TVertex Source => Paths.Source;

    /// <summary>Gets the distance to every reached vertex, enumerated in vertex insertion order.</summary>
    public IReadOnlyDictionary<TVertex, TCost> Distances => Paths.Distances;

    /// <inheritdoc cref="ShortestPathResult{TVertex, TEdge, TCost}.IsReachable(TVertex)"/>
    public bool IsReachable(TVertex vertex) => Paths.IsReachable(vertex);

    /// <inheritdoc cref="ShortestPathResult{TVertex, TEdge, TCost}.DistanceTo(TVertex)"/>
    public TCost? DistanceTo(TVertex vertex) => Paths.DistanceTo(vertex);

    /// <inheritdoc cref="ShortestPathResult{TVertex, TEdge, TCost}.TryGetDistance(TVertex, out TCost)"/>
    public bool TryGetDistance(TVertex vertex, out TCost distance) => Paths.TryGetDistance(vertex, out distance);

    /// <inheritdoc cref="ShortestPathResult{TVertex, TEdge, TCost}.PathTo(TVertex)"/>
    public GraphPath<TVertex, TEdge, TCost>? PathTo(TVertex target) => Paths.PathTo(target);

    /// <inheritdoc cref="ShortestPathResult{TVertex, TEdge, TCost}.TryGetPath(TVertex, out GraphPath{TVertex, TEdge, TCost})"/>
    public bool TryGetPath(TVertex target, [NotNullWhen(true)] out GraphPath<TVertex, TEdge, TCost>? path) =>
        Paths.TryGetPath(target, out path);

    /// <summary>
    /// Checks this result against <paramref name="graph"/>: proves the distances optimal, or the negative cycle real.
    /// </summary>
    /// <remarks>
    /// Without a negative cycle, it applies the full-run checks of
    /// <see cref="ShortestPathResult{TVertex, TEdge, TCost}.Verify(IReadOnlyDirectedGraph{TVertex, TEdge}, Func{TEdge, TCost}, double)"/>
    /// (negative weights allowed, and every edge from a reached vertex must lead to a reached vertex), in O(V + E), and
    /// claims <see cref="CertificateClaim.Optimal"/>. With a negative cycle, it checks that <see cref="NegativeCycle"/>
    /// is a closed walk along edges of the graph with negative total weight, in O(length of the cycle), and claims
    /// <see cref="CertificateClaim.Witnessed"/>.
    /// </remarks>
    /// <param name="graph">The graph to check against.</param>
    /// <param name="weight">Gets the cost of an edge; use the selector the search used.</param>
    /// <param name="tolerance">The relative tolerance for floating-point costs; integer and decimal costs compare exactly.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="weight"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="graph"/> does not contain a vertex of this result.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or not finite.</exception>
    public VerificationResult<TVertex, TEdge> Verify(IReadOnlyDirectedGraph<TVertex, TEdge> graph, Func<TEdge, TCost> weight, double tolerance = CostTolerance.Default)
    {
        var checkGraph = CheckGraph<TVertex, TEdge>.Of(graph);
        return HasNegativeCycle
            ? ShortestPathChecker.CheckNegativeCycle(NegativeCycle, checkGraph, weight, tolerance)
            : ShortestPathChecker.Check(Paths, checkGraph, weight, tolerance, allowEarlyStop: false);
    }
}
