namespace Net.Code.Graph.Algorithms.ShortestPaths;

/// <summary>
/// Represents shortest-path results from a single source vertex.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class ShortestPathResult<TVertex>
    where TVertex : notnull
{
    private readonly IEqualityComparer<TVertex> _comparer;
    private readonly IReadOnlyDictionary<TVertex, TVertex> _predecessors;
    private readonly IReadOnlyDictionary<TVertex, double> _distances;

    internal ShortestPathResult(
        TVertex source,
        IReadOnlyDictionary<TVertex, double> distances,
        IReadOnlyDictionary<TVertex, TVertex> predecessors,
        IEqualityComparer<TVertex> comparer)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(distances);
        ArgumentNullException.ThrowIfNull(predecessors);
        ArgumentNullException.ThrowIfNull(comparer);

        Source = source;
        _distances = distances;
        _predecessors = predecessors;
        _comparer = comparer;
    }

    /// <summary>
    /// Gets the source vertex used to compute paths.
    /// </summary>
    public TVertex Source { get; }

    /// <summary>
    /// Gets computed distances from the source to reached vertices.
    /// </summary>
    public IReadOnlyDictionary<TVertex, double> Distances => _distances;

    /// <summary>
    /// Gets the distance to a vertex.
    /// </summary>
    /// <param name="vertex">The target vertex.</param>
    /// <returns>The shortest distance, or <see cref="double.PositiveInfinity"/> if unreachable.</returns>
    public double GetDistance(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return _distances.TryGetValue(vertex, out var distance) ? distance : double.PositiveInfinity;
    }

    /// <summary>
    /// Tries to reconstruct a shortest path to a target vertex.
    /// </summary>
    /// <param name="target">The target vertex.</param>
    /// <param name="path">The resulting vertex path.</param>
    /// <returns><see langword="true"/> if a path exists; otherwise <see langword="false"/>.</returns>
    public bool TryGetPath(TVertex target, out IReadOnlyList<TVertex> path)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (!_distances.ContainsKey(target))
        {
            path = Array.Empty<TVertex>();
            return false;
        }

        var stack = new Stack<TVertex>();
        var current = target;
        stack.Push(current);

        while (!_comparer.Equals(current, Source))
        {
            if (!_predecessors.TryGetValue(current, out current))
            {
                path = Array.Empty<TVertex>();
                return false;
            }

            stack.Push(current);
        }

        path = stack.ToArray();
        return true;
    }
}
