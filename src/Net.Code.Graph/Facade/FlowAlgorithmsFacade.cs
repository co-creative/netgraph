using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Flow;

namespace Net.Code.Graph;

/// <summary>
/// Flow algorithms for a graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class FlowAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _graph;

    internal FlowAlgorithmsFacade(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes maximum flow and minimum cut with Edmonds-Karp.
    /// </summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="sink">Sink vertex.</param>
    /// <param name="capacitySelector">Edge capacity selector.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Maximum flow result.</returns>
    public MaxFlowResult<TVertex, TEdge> EdmondsKarpMaxFlow(
        TVertex source,
        TVertex sink,
        Func<TEdge, double> capacitySelector,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.EdmondsKarpMaxFlow(source, sink, capacitySelector, vertexComparer);
}
