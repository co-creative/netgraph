using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Measurements;
using Net.Code.Graph.Algorithms.ShortestPaths;

namespace Net.Code.Graph;

/// <summary>
/// Measurement algorithms for a directed graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class DirectedMeasurementAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyDirectedGraph<TVertex, TEdge> _graph;

    internal DirectedMeasurementAlgorithmsFacade(IReadOnlyDirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes out-degree for a vertex.
    /// </summary>
    /// <param name="vertex">Vertex to evaluate.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Out-degree.</returns>
    public int OutDegree(
        TVertex vertex,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.OutDegree(vertex, vertexComparer);

    /// <summary>
    /// Computes in-degree for a vertex.
    /// </summary>
    /// <param name="vertex">Vertex to evaluate.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>In-degree.</returns>
    public int InDegree(
        TVertex vertex,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.InDegree(vertex, vertexComparer);

    /// <summary>
    /// Computes out-degree for each vertex.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Out-degree map.</returns>
    public IReadOnlyDictionary<TVertex, int> OutDegrees(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.OutDegrees(vertexComparer);

    /// <summary>
    /// Computes in-degree for each vertex.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>In-degree map.</returns>
    public IReadOnlyDictionary<TVertex, int> InDegrees(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.InDegrees(vertexComparer);

    /// <summary>
    /// Computes eccentricity for a source vertex.
    /// </summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Shortest-path options.</param>
    /// <returns>Eccentricity value.</returns>
    public double Eccentricity(
        TVertex source,
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.Eccentricity(source, weightSelector, options);

    /// <summary>
    /// Computes graph radius.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Shortest-path options.</param>
    /// <returns>Radius value.</returns>
    public double Radius(
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.Radius(weightSelector, options);

    /// <summary>
    /// Computes graph diameter.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Shortest-path options.</param>
    /// <returns>Diameter value.</returns>
    public double Diameter(
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.Diameter(weightSelector, options);

    /// <summary>
    /// Computes eccentricities, radius, diameter, and centers.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="options">Shortest-path options.</param>
    /// <returns>Distance metrics result.</returns>
    public DistanceMetricsResult<TVertex> DistanceMetrics(
        Func<TEdge, double> weightSelector,
        ShortestPathOptions<TVertex>? options = null) =>
        _graph.DistanceMetrics(weightSelector, options);
}
