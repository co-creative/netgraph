namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Result of running Bellman-Ford shortest paths.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class BellmanFordResult<TVertex>
    where TVertex : notnull
{
    private readonly ShortestPathResult<TVertex> _paths;

    internal BellmanFordResult(
        ShortestPathResult<TVertex> paths,
        IReadOnlyCollection<TVertex> negativeCycleVertices)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(negativeCycleVertices);

        _paths = paths;
        NegativeCycleVertices = negativeCycleVertices;
    }

    /// <summary>
    /// Gets a value indicating whether a reachable negative cycle was detected.
    /// </summary>
    public bool HasNegativeCycle => NegativeCycleVertices.Count > 0;

    /// <summary>
    /// Gets vertices detected as part of, or affected by, a negative cycle.
    /// </summary>
    public IReadOnlyCollection<TVertex> NegativeCycleVertices { get; }

    /// <summary>
    /// Gets the distance to a vertex.
    /// </summary>
    /// <param name="vertex">Target vertex.</param>
    /// <returns>Distance from source or positive infinity if unreachable.</returns>
    public double GetDistance(TVertex vertex) => _paths.GetDistance(vertex);

    /// <summary>
    /// Tries to reconstruct a path to a target vertex.
    /// </summary>
    /// <param name="target">Target vertex.</param>
    /// <param name="path">Resulting path.</param>
    /// <returns><see langword="true"/> if a path exists; otherwise <see langword="false"/>.</returns>
    public bool TryGetPath(TVertex target, out IReadOnlyList<TVertex> path) => _paths.TryGetPath(target, out path);
}
