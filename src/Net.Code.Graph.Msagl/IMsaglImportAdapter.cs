namespace Net.Code.Graph.Msagl;

/// <summary>
/// Adapter contract for importing an MSAGL graph model into <c>Net.Code.Graph</c> structures.
/// </summary>
/// <typeparam name="TMsaglGraph">The MSAGL graph model type.</typeparam>
public interface IMsaglImportAdapter<TMsaglGraph>
{
    /// <summary>
    /// Determines whether the graph model is directed.
    /// </summary>
    /// <param name="graph">Graph model.</param>
    /// <returns><see langword="true"/> if directed; otherwise <see langword="false"/>.</returns>
    bool IsDirected(TMsaglGraph graph);

    /// <summary>
    /// Enumerates node ids.
    /// </summary>
    /// <param name="graph">Graph model.</param>
    /// <returns>Node ids.</returns>
    IEnumerable<string> GetNodeIds(TMsaglGraph graph);

    /// <summary>
    /// Enumerates edge records.
    /// </summary>
    /// <param name="graph">Graph model.</param>
    /// <returns>Edge records.</returns>
    IEnumerable<MsaglEdgeRecord> GetEdges(TMsaglGraph graph);
}
