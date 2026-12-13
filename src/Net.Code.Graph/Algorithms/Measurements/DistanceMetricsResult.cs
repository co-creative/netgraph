namespace Net.Code.Graph.Algorithms.Measurements;

/// <summary>
/// Result of graph distance measurements.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
public sealed class DistanceMetricsResult<TVertex>
    where TVertex : notnull
{
    internal DistanceMetricsResult(
        IReadOnlyDictionary<TVertex, double> eccentricities,
        double radius,
        double diameter,
        IReadOnlyList<TVertex> centers)
    {
        ArgumentNullException.ThrowIfNull(eccentricities);
        ArgumentNullException.ThrowIfNull(centers);

        Eccentricities = ReadOnlyResults.Dictionary(eccentricities);
        Radius = radius;
        Diameter = diameter;
        Centers = ReadOnlyResults.List(centers);
    }

    /// <summary>
    /// Gets eccentricity by vertex: the largest distance to any other vertex, or positive infinity when some vertex is unreachable.
    /// </summary>
    public IReadOnlyDictionary<TVertex, double> Eccentricities { get; }

    /// <summary>
    /// Gets radius (minimum eccentricity).
    /// </summary>
    public double Radius { get; }

    /// <summary>
    /// Gets diameter (maximum eccentricity).
    /// </summary>
    public double Diameter { get; }

    /// <summary>
    /// Gets center vertices (vertices with eccentricity equal to radius).
    /// </summary>
    public IReadOnlyList<TVertex> Centers { get; }

    /// <summary>
    /// Gets eccentricity for a vertex.
    /// </summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Eccentricity, or positive infinity when the vertex is not present in the result.</returns>
    public double GetEccentricity(TVertex vertex)
    {
        ArgumentNullException.ThrowIfNull(vertex);
        return Eccentricities.TryGetValue(vertex, out var value)
            ? value
            : double.PositiveInfinity;
    }
}
