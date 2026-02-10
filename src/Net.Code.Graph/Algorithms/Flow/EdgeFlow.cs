namespace Net.Code.Graph.Algorithms.Flow;

/// <summary>
/// Represents the computed flow value for an edge.
/// </summary>
/// <typeparam name="TEdge">The edge type.</typeparam>
/// <param name="Edge">The edge.</param>
/// <param name="Flow">Computed flow value on the edge.</param>
public readonly record struct EdgeFlow<TEdge>(TEdge Edge, double Flow);
