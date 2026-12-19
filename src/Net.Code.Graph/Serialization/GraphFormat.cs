namespace Net.Code.Graph.Serialization;

/// <summary>
/// A text format for graphs that <see cref="GraphReader"/> reads and <see cref="GraphWriter"/> writes.
/// </summary>
public enum GraphFormat
{
    /// <summary>GraphML, the XML format for graphs.</summary>
    GraphMl,

    /// <summary>The DOT language of Graphviz.</summary>
    Dot,

    /// <summary>Graph Modelling Language (GML).</summary>
    Gml,

    /// <summary>JSON Graph Format (JGF) version 2: a JSON document with a single <c>graph</c> object.</summary>
    Json,

    /// <summary>
    /// An edge list: a comma- or tab-separated table (RFC 4180) with a header row that names a <c>source</c> and a
    /// <c>target</c> column; every other column is an edge attribute.
    /// </summary>
    EdgeList,
}
