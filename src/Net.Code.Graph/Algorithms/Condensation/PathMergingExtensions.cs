using Net.Code.Graph.Algorithms.Condensation;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Hiding vertices of a directed graph while keeping the paths that pass through them.
/// </summary>
public static class PathMergingExtensions
{
    /// <summary>
    /// Builds a graph of the kept vertices, with one edge for every path between them that passes only hidden vertices.
    /// </summary>
    /// <remarks>
    /// No path passes a hidden vertex twice. An edge between two kept vertices stays, as a path of one edge, and a path
    /// that returns to the vertex it started from becomes a self-loop. Edges come out grouped by source in vertex
    /// insertion order. Without cycles among the hidden vertices the work is proportional to the total length of the
    /// paths. The number of paths can grow exponentially with the number of hidden vertices, so hide few vertices in
    /// densely connected parts, or pass a token that can stop the work.
    /// </remarks>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="keep">Whether a vertex stays; called once per vertex.</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>A new graph of the kept vertices.</returns>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static DirectedAdjacencyGraph<TVertex, MergedEdge<TVertex, TEdge>> MergePaths<TVertex, TEdge>(
        this IReadOnlyDirectedGraph<TVertex, TEdge> graph, Predicate<TVertex> keep, CancellationToken cancellationToken = default)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(keep);
        cancellationToken.ThrowIfCancellationRequested();

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var kept = new bool[topology.VertexCount];
        var merged = new DirectedAdjacencyGraph<TVertex, MergedEdge<TVertex, TEdge>>(0, 0, topology.Comparer);
        for (var v = 0; v < kept.Length; v++)
        {
            kept[v] = keep(topology.Vertices[v]);
            if (kept[v])
            {
                merged.AddVertex(topology.Vertices[v]);
            }
        }

        foreach (var path in CondensationCore.PathsBetween(topology, kept, cancellationToken))
        {
            var edges = new TEdge[path.Length];
            for (var i = 0; i < edges.Length; i++)
            {
                edges[i] = topology.Edges[path[i]];
            }

            merged.AddEdge(new MergedEdge<TVertex, TEdge>(
                topology.Vertices[topology.Sources[path[0]]], topology.Vertices[topology.Targets[path[^1]]], edges));
        }

        return merged;
    }
}
