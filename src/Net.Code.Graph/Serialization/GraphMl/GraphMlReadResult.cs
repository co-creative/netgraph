namespace Net.Code.Graph.Serialization.GraphMl;

/// <summary>
/// Result wrapper for GraphML read operations that return metadata in addition to a graph.
/// </summary>
/// <typeparam name="TGraph">The graph type.</typeparam>
public sealed class GraphMlReadResult<TGraph>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GraphMlReadResult{TGraph}"/> class.
    /// </summary>
    /// <param name="graph">The materialized graph.</param>
    /// <param name="dataKeys">Parsed GraphML key declarations.</param>
    /// <param name="graphData">Parsed graph-level data values.</param>
    public GraphMlReadResult(
        TGraph graph,
        IReadOnlyList<GraphMlDataKey> dataKeys,
        IReadOnlyDictionary<string, string> graphData)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(dataKeys);
        ArgumentNullException.ThrowIfNull(graphData);

        Graph = graph;
        DataKeys = dataKeys;
        GraphData = graphData;
    }

    /// <summary>
    /// Gets the materialized graph.
    /// </summary>
    public TGraph Graph { get; }

    /// <summary>
    /// Gets parsed GraphML key declarations.
    /// </summary>
    public IReadOnlyList<GraphMlDataKey> DataKeys { get; }

    /// <summary>
    /// Gets parsed graph-level data values keyed by GraphML key id.
    /// </summary>
    public IReadOnlyDictionary<string, string> GraphData { get; }
}
