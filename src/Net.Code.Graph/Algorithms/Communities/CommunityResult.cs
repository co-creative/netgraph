namespace Net.Code.Graph.Algorithms.Communities;

/// <summary>
/// A partition of the vertices of a graph into communities, with its modularity.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <remarks>
/// Communities are numbered by their first vertex in insertion order, and each lists its vertices in insertion order,
/// so the community of the first vertex is always community 0.
/// </remarks>
public sealed class CommunityResult<TVertex>
    where TVertex : notnull
{
    private readonly Func<TVertex, int> _communityOf;

    internal CommunityResult(IReadOnlyList<IReadOnlyList<TVertex>> communities, Func<TVertex, int> communityOf, double modularity)
    {
        var wrapped = new IReadOnlyList<TVertex>[communities.Count];
        for (var i = 0; i < wrapped.Length; i++)
        {
            wrapped[i] = ReadOnlyResults.List(communities[i]);
        }

        Communities = ReadOnlyResults.List(wrapped);
        _communityOf = communityOf;
        Modularity = modularity;
    }

    /// <summary>
    /// Gets the communities, each a list of vertices.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<TVertex>> Communities { get; }

    /// <summary>
    /// Gets the number of communities.
    /// </summary>
    public int Count => Communities.Count;

    /// <summary>
    /// Gets the modularity of the partition, at the resolution the algorithm ran with.
    /// </summary>
    /// <remarks>
    /// Modularity compares the weight of the edges inside communities with what a random graph with the same degrees
    /// would have there: values near 0 mean no community structure, and values above about 0.3 a clear one.
    /// </remarks>
    public double Modularity { get; }

    /// <summary>
    /// Gets the index of the community that contains a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>The index into <see cref="Communities"/>.</returns>
    /// <exception cref="KeyNotFoundException">The vertex is not in the graph.</exception>
    public int CommunityOf(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        var index = _communityOf(vertex);
        return index >= 0 ? index : throw new KeyNotFoundException($"The vertex '{vertex}' is not in the graph.");
    }

    /// <summary>
    /// Tries to get the index of the community that contains a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <param name="community">The index into <see cref="Communities"/> when the vertex is in the graph.</param>
    /// <returns><see langword="true"/> when the vertex is in the graph; otherwise <see langword="false"/>.</returns>
    public bool TryGetCommunityOf(TVertex vertex, out int community)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        community = _communityOf(vertex);
        return community >= 0;
    }
}
