using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Measurements;
using Net.Code.Graph.Algorithms.Traversal;

namespace Net.Code.Graph;

/// <summary>
/// Algorithm groups for a graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class GraphAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _graph;

    internal GraphAlgorithmsFacade(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Gets traversal algorithms.
    /// </summary>
    /// <returns>Traversal facade.</returns>
    public TraversalAlgorithmsFacade<TVertex, TEdge> Traversal() => new(_graph);

    /// <summary>
    /// Gets shortest path algorithms.
    /// </summary>
    /// <returns>Shortest path facade.</returns>
    public ShortestPathAlgorithmsFacade<TVertex, TEdge> ShortestPath() => new(_graph);

    /// <summary>
    /// Gets structure-analysis algorithms.
    /// </summary>
    /// <returns>Structure-analysis facade.</returns>
    public StructureAlgorithmsFacade<TVertex, TEdge> Structure() => new(_graph);

    /// <summary>
    /// Gets flow algorithms.
    /// </summary>
    /// <returns>Flow facade.</returns>
    public FlowAlgorithmsFacade<TVertex, TEdge> Flow() => new(_graph);

    /// <summary>
    /// Gets measurement algorithms.
    /// </summary>
    /// <returns>Measurement facade.</returns>
    public DirectedMeasurementAlgorithmsFacade<TVertex, TEdge> Measurements() => new(_graph);

    /// <summary>
    /// Gets ranking and centrality algorithms.
    /// </summary>
    /// <returns>Ranking facade.</returns>
    public DirectedRankingAlgorithmsFacade<TVertex, TEdge> Ranking() => new(_graph);
}
