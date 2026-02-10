using Net.Code.Graph.Abstractions;
using Net.Code.Graph.Algorithms.Measurements;

namespace Net.Code.Graph;

/// <summary>
/// Measurement algorithms for an undirected graph instance.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class UndirectedMeasurementAlgorithmsFacade<TVertex, TEdge>
    where TVertex : notnull
    where TEdge : IEdge<TVertex>
{
    private readonly IReadOnlyUndirectedGraph<TVertex, TEdge> _graph;

    internal UndirectedMeasurementAlgorithmsFacade(IReadOnlyUndirectedGraph<TVertex, TEdge> graph)
    {
        _graph = graph;
    }

    /// <summary>
    /// Computes degree for a vertex.
    /// </summary>
    /// <param name="vertex">Vertex to evaluate.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Degree value.</returns>
    public int Degree(
        TVertex vertex,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.Degree(vertex, vertexComparer);

    /// <summary>
    /// Computes degree for each vertex.
    /// </summary>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Degree map.</returns>
    public IReadOnlyDictionary<TVertex, int> Degrees(
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.Degrees(vertexComparer);

    /// <summary>
    /// Computes eccentricity for a source vertex.
    /// </summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Eccentricity value.</returns>
    public double Eccentricity(
        TVertex source,
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.Eccentricity(source, weightSelector, vertexComparer);

    /// <summary>
    /// Computes graph radius.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Radius value.</returns>
    public double Radius(
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.Radius(weightSelector, vertexComparer);

    /// <summary>
    /// Computes graph diameter.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Diameter value.</returns>
    public double Diameter(
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.Diameter(weightSelector, vertexComparer);

    /// <summary>
    /// Computes eccentricities, radius, diameter, and centers.
    /// </summary>
    /// <param name="weightSelector">Edge weight selector.</param>
    /// <param name="vertexComparer">Optional vertex comparer.</param>
    /// <returns>Distance metrics result.</returns>
    public DistanceMetricsResult<TVertex> DistanceMetrics(
        Func<TEdge, double> weightSelector,
        IEqualityComparer<TVertex>? vertexComparer = null) =>
        _graph.DistanceMetrics(weightSelector, vertexComparer);
}
