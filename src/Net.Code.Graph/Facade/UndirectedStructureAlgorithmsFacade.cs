using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Structure;

namespace Net.Code.Graph;

/// <summary>
/// Structure-analysis algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedStructureAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedStructureAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes articulation points and bridges.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Connectivity analysis result.</returns>
    public UndirectedConnectivityResult<TVertex, TEdge> AnalyzeConnectivity(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.AnalyzeConnectivity(vertexComparer);

    /// <summary>
    /// Computes articulation points.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Articulation points.</returns>
    public IReadOnlyList<TVertex> ArticulationPoints(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.ArticulationPoints(vertexComparer);

    /// <summary>
    /// Computes bridges.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Bridge edges.</returns>
    public IReadOnlyList<TEdge> Bridges(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.Bridges(vertexComparer);

    /// <summary>
    /// Computes Eulerian traversal details.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Eulerian traversal result.</returns>
    public EulerianTraversalResult<TVertex, TEdge> EulerianTraversal(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.EulerianTraversal(vertexComparer);

    /// <summary>
    /// Determines whether an Eulerian path exists.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns><see langword="true"/> when an Eulerian path exists.</returns>
    public bool HasEulerianPath(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.HasEulerianPath(vertexComparer);

    /// <summary>
    /// Determines whether an Eulerian circuit exists.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns><see langword="true"/> when an Eulerian circuit exists.</returns>
    public bool HasEulerianCircuit(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.HasEulerianCircuit(vertexComparer);
}
