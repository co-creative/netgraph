using Net.Code.Graph.Algorithms;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Cliques and vertex covers of undirected graphs.
/// </summary>
/// <remarks>
/// A clique is a set of vertices that are all adjacent to each other. Self-loops and parallel edges do not change
/// which sets are cliques, so they are ignored.
/// </remarks>
public static class CliqueExtensions
{
    /// <summary>
    /// Enumerates the maximal cliques: cliques that no other vertex can join. Uses the Bron–Kerbosch algorithm with
    /// Tomita's pivot.
    /// </summary>
    /// <remarks>
    /// The sequence is lazy: each clique is found when it is requested, so the caller can stop early, keep the best so
    /// far, or cancel. Every clique lists its vertices in insertion order, and the cliques come in the same order on
    /// every run. An isolated vertex is a clique of one. A graph can have exponentially many maximal cliques (up to
    /// 3^(V/3)), and the enumeration takes O(3^(V/3)) time in the worst case; on sparse graphs it is usually fast.
    /// The graph is read when the method is called; later changes do not affect the sequence.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="cancellationToken">A token that cancels the enumeration.</param>
    /// <returns>A lazily evaluated sequence of maximal cliques.</returns>
    /// <exception cref="OperationCanceledException">The enumeration was cancelled.</exception>
    public static IEnumerable<IReadOnlyList<TVertex>> MaximalCliques<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var neighbors = CliqueCore.SimpleNeighbors(topology);
        return CliqueCore.MaximalCliques(neighbors, atLeast: null, cancellationToken).Select(ids => ToVertices(topology, ids));
    }

    /// <summary>
    /// Finds a largest clique: a largest set of vertices that are all adjacent to each other.
    /// </summary>
    /// <remarks>
    /// Finding a maximum clique is NP-hard. This method runs Bron–Kerbosch with Tomita's pivot and skips every branch
    /// that cannot beat the largest clique found so far, which is fast on sparse graphs and graphs of a few hundred
    /// vertices, but exponential in the worst case; use <paramref name="cancellationToken"/> to bound it. To keep the
    /// best clique found before a deadline, enumerate <see cref="MaximalCliques{TVertex, TEdge}"/> instead. Among
    /// cliques of the largest size, the first one found is returned, the same on every run, with its vertices in
    /// insertion order. A graph without vertices gives an empty list.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="cancellationToken">A token that cancels the search.</param>
    /// <returns>The vertices of a maximum clique.</returns>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    public static IReadOnlyList<TVertex> MaximumClique<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var neighbors = CliqueCore.SimpleNeighbors(topology);
        int[] best = [];
        foreach (var clique in CliqueCore.MaximalCliques(neighbors, () => best.Length, cancellationToken))
        {
            best = clique;
        }

        return ToVertices(topology, best);
    }

    /// <summary>
    /// Finds a vertex cover, a set of vertices that touches every edge, with at most twice as many vertices as the
    /// smallest one.
    /// </summary>
    /// <remarks>
    /// The result is an approximation: finding a smallest vertex cover is NP-hard. The method takes the edges in
    /// insertion order and, for every edge with neither end in the cover yet, adds both ends. Those edges share no
    /// vertex, so any cover needs one end of each, which proves the factor of two. A self-loop puts its vertex in the
    /// cover. The vertices come in insertion order. Runs in O(V + E).
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>The vertices of the cover.</returns>
    public static IReadOnlyList<TVertex> ApproximateMinimumVertexCover<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var inCover = CliqueCore.ApproximateVertexCover(topology);
        var cover = new List<TVertex>();
        for (var v = 0; v < inCover.Length; v++)
        {
            if (inCover[v])
            {
                cover.Add(topology.Vertices[v]);
            }
        }

        return ReadOnlyResults.List(cover);
    }

    private static IReadOnlyList<TVertex> ToVertices<TVertex, TEdge>(Topology<TVertex, TEdge> topology, int[] ids)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        ReadOnlyResults.List(StructureCore.ToVertices(topology, ids, ids.Length));
}
