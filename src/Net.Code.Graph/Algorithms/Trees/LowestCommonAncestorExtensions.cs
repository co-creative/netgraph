using Net.Code.Graph.Algorithms.Trees;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Lowest common ancestors in rooted trees, answered offline for many pairs at once.
/// </summary>
/// <remarks>
/// The lowest common ancestor of two vertices in a rooted tree is the deepest vertex that has both below it, where a
/// vertex counts as below itself. Tarjan's offline algorithm answers all pairs in one depth-first pass, without
/// recursion, in O(V + E + P · α(V)) for <c>P</c> pairs, with α the slowly growing inverse Ackermann function.
/// </remarks>
public static class LowestCommonAncestorExtensions
{
    /// <summary>
    /// Finds the lowest common ancestor of every pair in a tree whose edges point from parent to child.
    /// </summary>
    /// <remarks>
    /// The tree is the part of the graph reachable from <paramref name="root"/>, which must be a tree: no vertex may be
    /// reached by two edges, and no edge may lead back to the root. Vertices that cannot be reached from the root have
    /// no ancestor in the tree, so their pairs have no answer.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="root">The root of the tree.</param>
    /// <param name="pairs">The pairs of vertices to find the lowest common ancestor of.</param>
    /// <returns>The lowest common ancestor of each pair.</returns>
    /// <exception cref="ArgumentException">The root or a vertex of a pair is not in the graph.</exception>
    /// <exception cref="InvalidOperationException">The part of the graph reachable from the root is not a tree.</exception>
    public static LowestCommonAncestorsResult<TVertex> LowestCommonAncestors<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex root,
        IEnumerable<(TVertex First, TVertex Second)> pairs)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Compute(Topology<TVertex, TEdge>.Of(graph), root, pairs);
    }

    /// <summary>
    /// Finds the lowest common ancestor of every pair in an undirected tree, rooted at a given vertex.
    /// </summary>
    /// <remarks>
    /// The tree is the connected component of <paramref name="root"/>, which must be a tree: no cycle, no self-loop and
    /// no parallel edges. Vertices in other components have no ancestor in the tree, so their pairs have no answer.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="root">The root of the tree.</param>
    /// <param name="pairs">The pairs of vertices to find the lowest common ancestor of.</param>
    /// <returns>The lowest common ancestor of each pair.</returns>
    /// <exception cref="ArgumentException">The root or a vertex of a pair is not in the graph.</exception>
    /// <exception cref="InvalidOperationException">The component of the root is not a tree.</exception>
    public static LowestCommonAncestorsResult<TVertex> LowestCommonAncestors<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        TVertex root,
        IEnumerable<(TVertex First, TVertex Second)> pairs)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Compute(Topology<TVertex, TEdge>.Of(graph), root, pairs);
    }

    private static LowestCommonAncestorsResult<TVertex> Compute<TVertex, TEdge>(
        Topology<TVertex, TEdge> topology,
        TVertex root,
        IEnumerable<(TVertex First, TVertex Second)> pairs)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var rootId = topology.GetRequiredId(root, nameof(root), "root");
        ArgumentNullException.ThrowIfNull(pairs);

        var list = pairs.ToArray();
        var ids = new (int First, int Second)[list.Length];
        var indexOfPair = new Dictionary<(int, int), int>();
        for (var i = 0; i < list.Length; i++)
        {
            ids[i] = (
                topology.GetRequiredId(list[i].First, nameof(pairs), "vertex of every pair"),
                topology.GetRequiredId(list[i].Second, nameof(pairs), "vertex of every pair"));
            indexOfPair.TryAdd(ids[i], i);
            indexOfPair.TryAdd((ids[i].Second, ids[i].First), i);
        }

        var answers = TreeCore.LowestCommonAncestors(topology, rootId, ids)
            ?? throw new InvalidOperationException("The part of the graph reachable from the root must be a tree.");

        var ancestors = new TVertex[list.Length];
        var found = new bool[list.Length];
        for (var i = 0; i < list.Length; i++)
        {
            if (answers[i] >= 0)
            {
                ancestors[i] = topology.Vertices[answers[i]];
                found[i] = true;
            }
        }

        return new LowestCommonAncestorsResult<TVertex>(
            topology.Vertices[rootId],
            [.. list.Select(pair => pair.First)],
            [.. list.Select(pair => pair.Second)],
            ancestors,
            found,
            (first, second) => topology.TryGetId(first, out var a) && topology.TryGetId(second, out var b) && indexOfPair.TryGetValue((a, b), out var index) ? index : -1);
    }
}
