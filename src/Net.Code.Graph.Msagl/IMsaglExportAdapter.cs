namespace Net.Code.Graph.Msagl;

/// <summary>
/// Adapter contract for exporting <c>Net.Code.Graph</c> graphs into an MSAGL graph model.
/// </summary>
/// <typeparam name="TMsaglGraph">The MSAGL graph model type.</typeparam>
public interface IMsaglExportAdapter<TMsaglGraph>
{
    /// <summary>
    /// Creates a new MSAGL graph model.
    /// </summary>
    /// <param name="directed"><see langword="true"/> for directed graphs; otherwise <see langword="false"/>.</param>
    /// <returns>New graph model instance.</returns>
    TMsaglGraph CreateGraph(bool directed);

    /// <summary>
    /// Adds a node.
    /// </summary>
    /// <param name="graph">Graph model.</param>
    /// <param name="id">Node id.</param>
    /// <param name="label">Optional node label.</param>
    void AddNode(TMsaglGraph graph, string id, string? label);

    /// <summary>
    /// Adds an edge.
    /// </summary>
    /// <param name="graph">Graph model.</param>
    /// <param name="sourceId">Source node id.</param>
    /// <param name="targetId">Target node id.</param>
    /// <param name="label">Optional edge label.</param>
    void AddEdge(TMsaglGraph graph, string sourceId, string targetId, string? label);
}
