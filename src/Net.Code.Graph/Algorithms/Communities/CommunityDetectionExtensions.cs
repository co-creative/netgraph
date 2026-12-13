using Net.Code.Graph.Algorithms.Communities;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Community detection for undirected graphs: groups of vertices that are more connected to each other than to the
/// rest of the graph.
/// </summary>
/// <remarks>
/// <para>
/// Modularity follows the convention of NetworkX. With <c>m</c> the total edge weight, <c>L_c</c> the weight of the
/// edges inside community <c>c</c> and <c>K_c</c> the sum of the degrees of its vertices,
/// <c>Q = Σ_c (L_c / m − γ (K_c / 2m)²)</c>, where <c>γ</c> is the resolution. A self-loop counts once in <c>m</c> and in
/// <c>L_c</c>, and twice in the degree of its vertex. A graph without edges, or whose edges all weigh 0, has
/// modularity 0.
/// </para>
/// <para>
/// Without a seed, the algorithms visit vertices in insertion order and always return the same partition. With a
/// seed, they visit vertices in an order shuffled by that seed, so the same seed gives the same partition.
/// Weights must be finite and non-negative; unweighted overloads give every edge weight 1.
/// </para>
/// </remarks>
public static class CommunityDetectionExtensions
{
    /// <summary>
    /// Finds communities with the Louvain method, which moves vertices between communities while modularity rises
    /// and then merges every community into one vertex, until nothing changes.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="resolution">The resolution γ: above 1 favors more, smaller communities; below 1 fewer, larger ones.</param>
    /// <param name="seed">The seed of the vertex order, or <see langword="null"/> for insertion order.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity at <paramref name="resolution"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="resolution"/> is negative or not finite.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static CommunityResult<TVertex> Louvain<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        double resolution = 1d,
        int? seed = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return RunLouvain(graph, weight: null, resolution, seed, cancellationToken);
    }

    /// <summary>
    /// Finds communities in a weighted graph with the Louvain method, which moves vertices between communities while
    /// modularity rises and then merges every community into one vertex, until nothing changes.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="resolution">The resolution γ: above 1 favors more, smaller communities; below 1 fewer, larger ones.</param>
    /// <param name="seed">The seed of the vertex order, or <see langword="null"/> for insertion order.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity at <paramref name="resolution"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="resolution"/> is negative or not finite, or a weight is negative or not finite.
    /// </exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static CommunityResult<TVertex> Louvain<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        double resolution = 1d,
        int? seed = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);
        return RunLouvain(graph, weight, resolution, seed, cancellationToken);
    }

    /// <summary>
    /// Finds communities with the Leiden algorithm, which improves on Louvain by refining every community before it
    /// merges them, so that every community it returns is connected.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="resolution">The resolution γ: above 1 favors more, smaller communities; below 1 fewer, larger ones.</param>
    /// <param name="theta">
    /// The randomness θ of the refinement step: a vertex joins a sub-community with probability proportional to
    /// <c>exp(ΔQ / θ)</c>, where ΔQ is the change in modularity. The smaller θ is compared with ΔQ, the more often the
    /// best merge wins.
    /// </param>
    /// <param name="seed">
    /// The seed of the vertex order and the refinement step, or <see langword="null"/> for insertion order and a fixed
    /// refinement seed.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity at <paramref name="resolution"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="resolution"/> is negative or not finite, or <paramref name="theta"/> is not positive and finite.
    /// </exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static CommunityResult<TVertex> Leiden<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        double resolution = 1d,
        double theta = 0.01d,
        int? seed = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return RunLeiden(graph, weight: null, resolution, theta, seed, cancellationToken);
    }

    /// <summary>
    /// Finds communities in a weighted graph with the Leiden algorithm, which improves on Louvain by refining every
    /// community before it merges them, so that every community it returns is connected.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="resolution">The resolution γ: above 1 favors more, smaller communities; below 1 fewer, larger ones.</param>
    /// <param name="theta">
    /// The randomness θ of the refinement step: a vertex joins a sub-community with probability proportional to
    /// <c>exp(ΔQ / θ)</c>, where ΔQ is the change in modularity. The smaller θ is compared with ΔQ, the more often the
    /// best merge wins.
    /// </param>
    /// <param name="seed">
    /// The seed of the vertex order and the refinement step, or <see langword="null"/> for insertion order and a fixed
    /// refinement seed.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity at <paramref name="resolution"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="resolution"/> is negative or not finite, <paramref name="theta"/> is not positive and finite,
    /// or a weight is negative or not finite.
    /// </exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static CommunityResult<TVertex> Leiden<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        double resolution = 1d,
        double theta = 0.01d,
        int? seed = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);
        return RunLeiden(graph, weight, resolution, theta, seed, cancellationToken);
    }

    /// <summary>
    /// Finds communities with label propagation: every vertex in turn takes the label that most of its neighbors
    /// carry, until no label changes. Faster than Louvain, but with a lower modularity.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="seed">
    /// The seed of the vertex order and of the choice between tied labels, or <see langword="null"/> for insertion order
    /// and the tied label met first among the vertex's edges.
    /// </param>
    /// <param name="maxIterations">The largest number of rounds over all vertices.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity at resolution 1.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxIterations"/> is not positive.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static CommunityResult<TVertex> LabelPropagation<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        int? seed = null,
        int maxIterations = 100,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return RunLabelPropagation(graph, weight: null, seed, maxIterations, cancellationToken);
    }

    /// <summary>
    /// Finds communities in a weighted graph with label propagation: every vertex in turn takes the label with the
    /// largest total edge weight among its neighbors, until no label changes.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="seed">
    /// The seed of the vertex order and of the choice between tied labels, or <see langword="null"/> for insertion order
    /// and the tied label met first among the vertex's edges.
    /// </param>
    /// <param name="maxIterations">The largest number of rounds over all vertices.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The communities and their modularity at resolution 1.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxIterations"/> is not positive, or a weight is negative or not finite.
    /// </exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static CommunityResult<TVertex> LabelPropagation<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double> weight,
        int? seed = null,
        int maxIterations = 100,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(weight);
        return RunLabelPropagation(graph, weight, seed, maxIterations, cancellationToken);
    }

    /// <summary>
    /// Computes the modularity of a partition of the vertices into communities.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="communities">The communities; every vertex of the graph must be in exactly one of them.</param>
    /// <param name="resolution">The resolution γ.</param>
    /// <returns>The modularity, between −0.5 and 1 at resolution 1.</returns>
    /// <exception cref="ArgumentException"><paramref name="communities"/> is not a partition of the vertices.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="resolution"/> is negative or not finite.</exception>
    public static double Modularity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEnumerable<IEnumerable<TVertex>> communities,
        double resolution = 1d)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(communities);
        return ComputeModularity(graph, weight: null, communities, resolution);
    }

    /// <summary>
    /// Computes the modularity of a partition of the vertices of a weighted graph into communities.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="communities">The communities; every vertex of the graph must be in exactly one of them.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="resolution">The resolution γ.</param>
    /// <returns>The modularity, between −0.5 and 1 at resolution 1.</returns>
    /// <exception cref="ArgumentException"><paramref name="communities"/> is not a partition of the vertices.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="resolution"/> is negative or not finite, or a weight is negative or not finite.
    /// </exception>
    public static double Modularity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        IEnumerable<IEnumerable<TVertex>> communities,
        Func<TEdge, double> weight,
        double resolution = 1d)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(communities);
        ArgumentNullException.ThrowIfNull(weight);
        return ComputeModularity(graph, weight, communities, resolution);
    }

    /// <summary>
    /// Computes the modularity of the partition that puts vertices with the same label in the same community.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="communityOf">Gets the community label of a vertex; called once per vertex.</param>
    /// <param name="resolution">The resolution γ.</param>
    /// <returns>The modularity, between −0.5 and 1 at resolution 1.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="resolution"/> is negative or not finite.</exception>
    public static double Modularity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, int> communityOf,
        double resolution = 1d)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(communityOf);
        return ComputeModularity(graph, weight: null, communityOf, resolution);
    }

    /// <summary>
    /// Computes the modularity of the partition of a weighted graph that puts vertices with the same label in the same
    /// community.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="communityOf">Gets the community label of a vertex; called once per vertex.</param>
    /// <param name="weight">Gets the weight of an edge (finite, non-negative); called once per edge.</param>
    /// <param name="resolution">The resolution γ.</param>
    /// <returns>The modularity, between −0.5 and 1 at resolution 1.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="resolution"/> is negative or not finite, or a weight is negative or not finite.
    /// </exception>
    public static double Modularity<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TVertex, int> communityOf,
        Func<TEdge, double> weight,
        double resolution = 1d)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(communityOf);
        ArgumentNullException.ThrowIfNull(weight);
        return ComputeModularity(graph, weight, communityOf, resolution);
    }

    private static CommunityResult<TVertex> RunLouvain<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double>? weight,
        double resolution,
        int? seed,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ValidateResolution(resolution);
        cancellationToken.ThrowIfCancellationRequested();
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var level = Level(topology, weight);
        return ToResult(topology, level, CommunityCore.Louvain(level, resolution, seed, cancellationToken), resolution);
    }

    private static CommunityResult<TVertex> RunLeiden<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double>? weight,
        double resolution,
        double theta,
        int? seed,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ValidateResolution(resolution);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(theta);
        if (!double.IsFinite(theta))
        {
            throw new ArgumentOutOfRangeException(nameof(theta), theta, "Theta must be a positive finite number.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var level = Level(topology, weight);
        return ToResult(topology, level, CommunityCore.Leiden(level, resolution, theta, seed, cancellationToken), resolution);
    }

    private static CommunityResult<TVertex> RunLabelPropagation<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double>? weight,
        int? seed,
        int maxIterations,
        CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxIterations);
        cancellationToken.ThrowIfCancellationRequested();
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var level = Level(topology, weight);
        return ToResult(topology, level, CommunityCore.LabelPropagation(level, seed, maxIterations, cancellationToken), resolution: 1d);
    }

    private static double ComputeModularity<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double>? weight,
        IEnumerable<IEnumerable<TVertex>> communities,
        double resolution)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ValidateResolution(resolution);
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var community = new int[topology.VertexCount];
        Array.Fill(community, -1);
        var count = 0;
        foreach (var members in communities)
        {
            if (members is null)
            {
                throw new ArgumentException("A community must not be null.", nameof(communities));
            }

            foreach (var vertex in members)
            {
                if (vertex is null || !topology.TryGetId(vertex, out var id))
                {
                    throw new ArgumentException($"The vertex '{vertex}' is not in the graph.", nameof(communities));
                }

                if (community[id] >= 0)
                {
                    throw new ArgumentException($"The vertex '{vertex}' is in more than one community.", nameof(communities));
                }

                community[id] = count;
            }

            count++;
        }

        var missing = Array.IndexOf(community, -1);
        if (missing >= 0)
        {
            throw new ArgumentException($"The vertex '{topology.Vertices[missing]}' is in no community.", nameof(communities));
        }

        return CommunityCore.Modularity(Level(topology, weight), community, count, resolution);
    }

    private static double ComputeModularity<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        Func<TEdge, double>? weight,
        Func<TVertex, int> communityOf,
        double resolution)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ValidateResolution(resolution);
        var topology = Topology<TVertex, TEdge>.Of(graph);
        var community = new int[topology.VertexCount];
        var ids = new Dictionary<int, int>();
        for (var v = 0; v < community.Length; v++)
        {
            var label = communityOf(topology.Vertices[v]);
            if (!ids.TryGetValue(label, out var id))
            {
                id = ids.Count;
                ids.Add(label, id);
            }

            community[v] = id;
        }

        return CommunityCore.Modularity(Level(topology, weight), community, ids.Count, resolution);
    }

    private static CommunityResult<TVertex> ToResult<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        CommunityCore.Level level,
        int[] community,
        double resolution)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var count = community.Length == 0 ? 0 : community.Max() + 1;
        var sizes = new int[count];
        foreach (var c in community)
        {
            sizes[c]++;
        }

        var lists = new TVertex[count][];
        for (var c = 0; c < count; c++)
        {
            lists[c] = new TVertex[sizes[c]];
            sizes[c] = 0;
        }

        for (var v = 0; v < community.Length; v++)
        {
            var c = community[v];
            lists[c][sizes[c]++] = topology.Vertices[v];
        }

        return new CommunityResult<TVertex>(
            lists,
            vertex => topology.TryGetId(vertex, out var id) ? community[id] : -1,
            CommunityCore.Modularity(level, community, count, resolution));
    }

    private static CommunityCore.Level Level<TVertex, TEdge>(Topology<TVertex, TEdge> topology, Func<TEdge, double>? weight)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var weights = weight is null ? null : CommunityCore.EvaluateWeights(topology.Edges, topology.EdgeCount, weight);
        return CommunityCore.FromTopology(topology, weights);
    }

    private static void ValidateResolution(double resolution)
    {
        if (!double.IsFinite(resolution) || resolution < 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(resolution), resolution, "The resolution must be a finite, non-negative number.");
        }
    }
}
