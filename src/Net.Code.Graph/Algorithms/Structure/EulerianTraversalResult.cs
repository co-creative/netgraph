namespace Net.Code.Graph.Algorithms.Structure;

/// <summary>
/// Result of Eulerian path/circuit analysis on a directed or undirected graph.
/// </summary>
/// <typeparam name="TVertex">The vertex type.</typeparam>
/// <typeparam name="TEdge">The edge type.</typeparam>
public sealed class EulerianTraversalResult<TVertex, TEdge>
{
    internal EulerianTraversalResult(
        bool hasEulerianPath,
        bool hasEulerianCircuit,
        IReadOnlyList<TVertex> vertexPath,
        IReadOnlyList<TEdge> edgePath)
    {
        ArgumentNullException.ThrowIfNull(vertexPath);
        ArgumentNullException.ThrowIfNull(edgePath);

        HasEulerianPath = hasEulerianPath;
        HasEulerianCircuit = hasEulerianCircuit;
        VertexPath = ReadOnlyResults.List(vertexPath);
        EdgePath = ReadOnlyResults.List(edgePath);
    }

    /// <summary>
    /// Gets a value indicating whether the graph has an Eulerian path.
    /// </summary>
    public bool HasEulerianPath { get; }

    /// <summary>
    /// Gets a value indicating whether the graph has an Eulerian circuit.
    /// </summary>
    public bool HasEulerianCircuit { get; }

    /// <summary>
    /// Gets the Eulerian vertex sequence when one exists.
    /// </summary>
    public IReadOnlyList<TVertex> VertexPath { get; }

    /// <summary>
    /// Gets the Eulerian edge sequence when one exists.
    /// </summary>
    public IReadOnlyList<TEdge> EdgePath { get; }
}
