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
    /// Finds the connected components: maximal groups of vertices joined by a path.
    /// </summary>
    /// <returns>The components.</returns>
    public ConnectedComponentsResult<TVertex> ConnectedComponents() =>
        _graph.ConnectedComponents();

    /// <summary>
    /// Computes articulation points and bridges.
    /// </summary>
    /// <returns>Connectivity analysis result.</returns>
    public UndirectedConnectivityResult<TVertex, TEdge> AnalyzeConnectivity() =>
        _graph.AnalyzeConnectivity();

    /// <summary>
    /// Computes articulation points.
    /// </summary>
    /// <returns>Articulation points.</returns>
    public IReadOnlyList<TVertex> ArticulationPoints() =>
        _graph.ArticulationPoints();

    /// <summary>
    /// Computes bridges.
    /// </summary>
    /// <returns>Bridge edges.</returns>
    public IReadOnlyList<TEdge> Bridges() =>
        _graph.Bridges();

    /// <summary>
    /// Computes Eulerian traversal details.
    /// </summary>
    /// <returns>Eulerian traversal result.</returns>
    public EulerianTraversalResult<TVertex, TEdge> EulerianTraversal() =>
        _graph.EulerianTraversal();

    /// <summary>
    /// Determines whether an Eulerian path exists.
    /// </summary>
    /// <returns><see langword="true"/> when an Eulerian path exists.</returns>
    public bool HasEulerianPath() =>
        _graph.HasEulerianPath();

    /// <summary>
    /// Determines whether an Eulerian circuit exists.
    /// </summary>
    /// <returns><see langword="true"/> when an Eulerian circuit exists.</returns>
    public bool HasEulerianCircuit() =>
        _graph.HasEulerianCircuit();
}
