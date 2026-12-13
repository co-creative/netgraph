using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Structure;

namespace Net.Code.Graph;

/// <summary>
/// Structure-analysis algorithms for a graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class StructureAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _graph;

    internal StructureAlgorithmsFacade(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes a topological order.
    /// </summary>
    /// <returns>Topological sort result.</returns>
    public TopologicalSortResult<TVertex> TopologicalSort() =>
        _graph.TopologicalSort();

    /// <summary>
    /// Computes weakly connected components.
    /// </summary>
    /// <returns>Connected components result.</returns>
    public ConnectedComponentsResult<TVertex> WeaklyConnectedComponents() =>
        _graph.WeaklyConnectedComponents();

    /// <summary>
    /// Computes strongly connected components.
    /// </summary>
    /// <returns>Connected components result.</returns>
    public ConnectedComponentsResult<TVertex> StronglyConnectedComponents() =>
        _graph.StronglyConnectedComponents();
}
