namespace Net.Code.Graph.Serialization.GraphMl;

/// <summary>
/// Declares where a GraphML data key can be used.
/// </summary>
public enum GraphMlDataKeyTarget
{
    /// <summary>
    /// Data key applies to graph-level data.
    /// </summary>
    Graph,

    /// <summary>
    /// Data key applies to node-level data.
    /// </summary>
    Node,

    /// <summary>
    /// Data key applies to edge-level data.
    /// </summary>
    Edge,

    /// <summary>
    /// Data key applies to graph, node, and edge data.
    /// </summary>
    All
}
