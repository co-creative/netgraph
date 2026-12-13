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
    /// <returns>Degree value.</returns>
    public int Degree(
        TVertex vertex) =>
        _graph.Degree(vertex);

    /// <summary>
    /// Computes degree for each vertex.
    /// </summary>
    /// <returns>Degree map.</returns>
    public IReadOnlyDictionary<TVertex, int> Degrees() =>
        _graph.Degrees();

    /// <summary>
    /// Computes eccentricity for a source vertex.
    /// </summary>
    /// <param name="source">Source vertex.</param>
    /// <param name="weight">Edge weight selector.</param>
    /// <returns>The largest distance from <paramref name="source"/> to any vertex, or <see cref="double.PositiveInfinity"/> when some vertex is unreachable from it.</returns>
    public double Eccentricity(
        TVertex source,
        Func<TEdge, double> weight) =>
        _graph.Eccentricity(source, weight);

    /// <summary>
    /// Computes graph radius.
    /// </summary>
    /// <param name="weight">Edge weight selector.</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>The smallest eccentricity, or <see cref="double.PositiveInfinity"/> when no vertex reaches every other vertex.</returns>
    public double Radius(
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default) =>
        _graph.Radius(weight, cancellationToken);

    /// <summary>
    /// Computes graph diameter.
    /// </summary>
    /// <param name="weight">Edge weight selector.</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>The largest eccentricity, or <see cref="double.PositiveInfinity"/> when the graph is not (strongly) connected.</returns>
    public double Diameter(
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default) =>
        _graph.Diameter(weight, cancellationToken);

    /// <summary>
    /// Computes eccentricities, radius, diameter, and centers.
    /// </summary>
    /// <param name="weight">Edge weight selector.</param>
    /// <param name="cancellationToken">A token that cancels the computation between searches.</param>
    /// <returns>Distance metrics result.</returns>
    public DistanceMetricsResult<TVertex> DistanceMetrics(
        Func<TEdge, double> weight,
        CancellationToken cancellationToken = default) =>
        _graph.DistanceMetrics(weight, cancellationToken);
}
