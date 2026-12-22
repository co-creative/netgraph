using Net.Code.Graph.Algorithms.Exact;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Search for Hamiltonian cycles, cycles that pass through every vertex of a graph exactly once.
/// </summary>
/// <remarks>
/// Deciding whether a graph has a Hamiltonian cycle is NP-complete. The search extends a path one vertex at a time, drops
/// it as soon as the remaining vertices cannot all be visited, and takes exponential time in the worst case. Set limits
/// in <see cref="ExactSearchOptions"/> when the graph has more than a few dozen vertices. A cycle uses no edge twice, so a
/// graph of one vertex needs a self-loop, and an undirected graph of two vertices needs two edges between them. A graph
/// without vertices has no Hamiltonian cycle.
/// </remarks>
public static class HamiltonianExtensions
{
    /// <summary>
    /// Finds a cycle that follows the edges' directions through every vertex exactly once, or proves that there is none.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">The limits of the search; without them it runs until the question is decided.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>The cycle, or whether it does not exist or a limit left the question undecided.</returns>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    public static HamiltonianCycleResult<TVertex, TEdge> HamiltonianCycle<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        ExactSearchOptions? options = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Find(Topology<TVertex, TEdge>.Of(graph), options, cancellationToken);
    }

    /// <summary>
    /// Finds a cycle through every vertex exactly once, or proves that there is none.
    /// </summary>
    /// <remarks>
    /// An undirected graph that is not connected, has a cut vertex, or is bipartite with sides of different size is ruled
    /// out in O(V + E), whatever the limits are.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">The limits of the search; without them it runs until the question is decided.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>The cycle, or whether it does not exist or a limit left the question undecided.</returns>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    public static HamiltonianCycleResult<TVertex, TEdge> HamiltonianCycle<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        ExactSearchOptions? options = null,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Find(Topology<TVertex, TEdge>.Of(graph), options, cancellationToken);
    }

    private static HamiltonianCycleResult<TVertex, TEdge> Find<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology, ExactSearchOptions? options, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var (status, order, edgeIds) = HamiltonianCore.Find(topology, new SearchBudget(options, cancellationToken));
        if (status != HamiltonianCycleStatus.Found)
        {
            return new HamiltonianCycleResult<TVertex, TEdge>(status, [], []);
        }

        return new HamiltonianCycleResult<TVertex, TEdge>(
            status,
            [.. order.Select(id => topology.Vertices[id]), topology.Vertices[order[0]]],
            [.. edgeIds.Select(id => topology.Edges[id])]);
    }
}
