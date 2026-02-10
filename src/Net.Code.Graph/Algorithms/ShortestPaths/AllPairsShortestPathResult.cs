namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Represents shortest-path results between all source/target vertex pairs.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class AllPairsShortestPathResult<TVertex>
    where TVertex : notnull
{
    private readonly IEqualityComparer<TVertex> _comparer;
    private readonly IReadOnlyDictionary<TVertex, IReadOnlyDictionary<TVertex, double>> _distances;
    private readonly IReadOnlyDictionary<TVertex, IReadOnlyDictionary<TVertex, TVertex>> _next;

    internal AllPairsShortestPathResult(
        IReadOnlyList<TVertex> vertices,
        IReadOnlyDictionary<TVertex, IReadOnlyDictionary<TVertex, double>> distances,
        IReadOnlyDictionary<TVertex, IReadOnlyDictionary<TVertex, TVertex>> next,
        IEqualityComparer<TVertex> comparer,
        bool hasNegativeCycle)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(distances);
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(comparer);

        Vertices = vertices;
        _distances = distances;
        _next = next;
        _comparer = comparer;
        HasNegativeCycle = hasNegativeCycle;
    }

    /// <summary>
    /// Gets vertices used in the computation order.
    /// </summary>
    public IReadOnlyList<TVertex> Vertices { get; }

    /// <summary>
    /// Gets a value indicating whether at least one negative cycle was detected.
    /// </summary>
    public bool HasNegativeCycle { get; }

    /// <summary>
    /// Gets computed pairwise distances.
    /// </summary>
    public IReadOnlyDictionary<TVertex, IReadOnlyDictionary<TVertex, double>> Distances => _distances;

    /// <summary>
    /// Gets the shortest distance from <paramref name="source"/> to <paramref name="target"/>.
    /// </summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <returns>The shortest distance, or <see cref="double.PositiveInfinity"/> when unreachable.</returns>
    public double GetDistance(TVertex source, TVertex target)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        return TryGetDistance(source, target, out var distance)
            ? distance
            : double.PositiveInfinity;
    }

    /// <summary>
    /// Tries to get the shortest distance from <paramref name="source"/> to <paramref name="target"/>.
    /// </summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <param name="distance">The computed distance when available.</param>
    /// <returns><see langword="true"/> when reachable; otherwise <see langword="false"/>.</returns>
    public bool TryGetDistance(TVertex source, TVertex target, out double distance)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if (_distances.TryGetValue(source, out var row) && row.TryGetValue(target, out distance))
        {
            return true;
        }

        distance = double.PositiveInfinity;
        return false;
    }

    /// <summary>
    /// Tries to reconstruct a shortest path between two vertices.
    /// </summary>
    /// <param name="source">The source vertex.</param>
    /// <param name="target">The target vertex.</param>
    /// <param name="path">The resulting vertex path.</param>
    /// <returns><see langword="true"/> if a path exists; otherwise <see langword="false"/>.</returns>
    public bool TryGetPath(TVertex source, TVertex target, out IReadOnlyList<TVertex> path)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if (!TryGetDistance(source, target, out _))
        {
            path = Array.Empty<TVertex>();
            return false;
        }

        if (_comparer.Equals(source, target))
        {
            path = [source];
            return true;
        }

        var steps = new List<TVertex> { source };
        var current = source;
        var hopLimit = Math.Max(1, Vertices.Count + 1);

        for (var hop = 0; hop < hopLimit; hop++)
        {
            if (!_next.TryGetValue(current, out var row) || !row.TryGetValue(target, out var next))
            {
                path = Array.Empty<TVertex>();
                return false;
            }

            steps.Add(next);
            if (_comparer.Equals(next, target))
            {
                path = steps;
                return true;
            }

            current = next;
        }

        path = Array.Empty<TVertex>();
        return false;
    }
}
