using Net.Code.Graph.Algorithms.Coloring;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// Coloring algorithms for undirected graphs.
/// </summary>
public static class ColoringExtensions
{
    /// <summary>
    /// Computes a deterministic greedy vertex coloring: vertices are colored in insertion order, each with the smallest
    /// color that none of its already colored neighbors has. Runs in O(|V| + |E|).
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <returns>Coloring result.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the graph contains a self-loop.
    /// </exception>
    public static GraphColoringResult<TVertex> GreedyColoring<TVertex, TEdge>(
        this IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);

        var topology = Topology<TVertex, TEdge>.Of(graph);
        var (colors, colorCount) = ColoringCore.Greedy(topology);
        var colorByVertex = new Dictionary<TVertex, int>(topology.VertexCount, topology.Comparer);
        for (var v = 0; v < topology.VertexCount; v++)
        {
            colorByVertex.Add(topology.Vertices[v], colors[v]);
        }

        return new GraphColoringResult<TVertex>(colorByVertex, colorCount);
    }
}
