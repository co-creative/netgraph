using Net.Code.Graph.Algorithms.Communities;

namespace Net.Code.Graph;

/// <summary>
/// Community detection algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedCommunityAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedCommunityAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Finds communities with the Louvain method.
    /// </summary>
    /// <param name="resolution">The resolution γ: above 1 favors more, smaller communities; below 1 fewer, larger ones.</param>
    /// <param name="seed">The seed of the vertex order, or <see langword="null"/> for insertion order.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity.</returns>
    public CommunityResult<TVertex> Louvain(
        double resolution = 1d,
        int? seed = null,
        CancellationToken cancellationToken = default) =>
        _graph.Louvain(resolution, seed, cancellationToken);

    /// <summary>
    /// Finds communities in a weighted graph with the Louvain method.
    /// </summary>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative).</param>
    /// <param name="resolution">The resolution γ: above 1 favors more, smaller communities; below 1 fewer, larger ones.</param>
    /// <param name="seed">The seed of the vertex order, or <see langword="null"/> for insertion order.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity.</returns>
    public CommunityResult<TVertex> Louvain(
        Func<TEdge, double> weight,
        double resolution = 1d,
        int? seed = null,
        CancellationToken cancellationToken = default) =>
        _graph.Louvain(weight, resolution, seed, cancellationToken);

    /// <summary>
    /// Finds connected communities with the Leiden algorithm.
    /// </summary>
    /// <param name="resolution">The resolution γ: above 1 favors more, smaller communities; below 1 fewer, larger ones.</param>
    /// <param name="theta">The randomness θ of the refinement step.</param>
    /// <param name="seed">The seed of the vertex order and the refinement step, or <see langword="null"/> for a fixed one.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity.</returns>
    public CommunityResult<TVertex> Leiden(
        double resolution = 1d,
        double theta = 0.01d,
        int? seed = null,
        CancellationToken cancellationToken = default) =>
        _graph.Leiden(resolution, theta, seed, cancellationToken);

    /// <summary>
    /// Finds connected communities in a weighted graph with the Leiden algorithm.
    /// </summary>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative).</param>
    /// <param name="resolution">The resolution γ: above 1 favors more, smaller communities; below 1 fewer, larger ones.</param>
    /// <param name="theta">The randomness θ of the refinement step.</param>
    /// <param name="seed">The seed of the vertex order and the refinement step, or <see langword="null"/> for a fixed one.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity.</returns>
    public CommunityResult<TVertex> Leiden(
        Func<TEdge, double> weight,
        double resolution = 1d,
        double theta = 0.01d,
        int? seed = null,
        CancellationToken cancellationToken = default) =>
        _graph.Leiden(weight, resolution, theta, seed, cancellationToken);

    /// <summary>
    /// Finds communities with label propagation.
    /// </summary>
    /// <param name="seed">The seed of the vertex order and tie-breaking, or <see langword="null"/> for insertion order.</param>
    /// <param name="maxIterations">The largest number of rounds over all vertices.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity.</returns>
    public CommunityResult<TVertex> LabelPropagation(
        int? seed = null,
        int maxIterations = 100,
        CancellationToken cancellationToken = default) =>
        _graph.LabelPropagation(seed, maxIterations, cancellationToken);

    /// <summary>
    /// Finds communities in a weighted graph with label propagation.
    /// </summary>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative).</param>
    /// <param name="seed">The seed of the vertex order and tie-breaking, or <see langword="null"/> for insertion order.</param>
    /// <param name="maxIterations">The largest number of rounds over all vertices.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity.</returns>
    public CommunityResult<TVertex> LabelPropagation(
        Func<TEdge, double> weight,
        int? seed = null,
        int maxIterations = 100,
        CancellationToken cancellationToken = default) =>
        _graph.LabelPropagation(weight, seed, maxIterations, cancellationToken);

    /// <summary>
    /// Computes the modularity of a partition of the vertices into communities.
    /// </summary>
    /// <param name="communities">The communities; every vertex must be in exactly one of them.</param>
    /// <param name="resolution">The resolution γ.</param>
    /// <returns>The modularity.</returns>
    public double Modularity(IEnumerable<IEnumerable<TVertex>> communities, double resolution = 1d) =>
        _graph.Modularity(communities, resolution);

    /// <summary>
    /// Computes the modularity of a partition of the vertices of a weighted graph into communities.
    /// </summary>
    /// <param name="communities">The communities; every vertex must be in exactly one of them.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative).</param>
    /// <param name="resolution">The resolution γ.</param>
    /// <returns>The modularity.</returns>
    public double Modularity(IEnumerable<IEnumerable<TVertex>> communities, Func<TEdge, double> weight, double resolution = 1d) =>
        _graph.Modularity(communities, weight, resolution);

    /// <summary>
    /// Computes the modularity of the partition that puts vertices with the same label in the same community.
    /// </summary>
    /// <param name="communityOf">Gets the community label of a vertex.</param>
    /// <param name="resolution">The resolution γ.</param>
    /// <returns>The modularity.</returns>
    public double Modularity(Func<TVertex, int> communityOf, double resolution = 1d) =>
        _graph.Modularity(communityOf, resolution);

    /// <summary>
    /// Computes the modularity of the partition of a weighted graph that puts vertices with the same label in the same
    /// community.
    /// </summary>
    /// <param name="communityOf">Gets the community label of a vertex.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative).</param>
    /// <param name="resolution">The resolution γ.</param>
    /// <returns>The modularity.</returns>
    public double Modularity(Func<TVertex, int> communityOf, Func<TEdge, double> weight, double resolution = 1d) =>
        _graph.Modularity(communityOf, weight, resolution);
}
