using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Net.Code.Graph.Abstractions;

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
    internal BellmanFordResult(ShortestPathResult<TVertex, TEdge, TCost> paths, IReadOnlyList<TVertex> negativeCycleVertices)
    {
        Paths = paths;
        NegativeCycleVertices = ReadOnlyResults.List(negativeCycleVertices);
    }

    /// <summary>Gets the shortest paths found.</summary>
    public ShortestPathResult<TVertex, TEdge, TCost> Paths { get; }

    /// <summary>Gets a value indicating whether a negative cycle is reachable from the source.</summary>
    public bool HasNegativeCycle => NegativeCycleVertices.Count > 0;

    /// <summary>Gets the endpoints of the edges that could still be relaxed after |V| - 1 rounds, in edge order.</summary>
    public IReadOnlyList<TVertex> NegativeCycleVertices { get; }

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
}
