using Net.Code.Graph.Serialization;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.Playground;

/// <summary>
/// Turns graph text into the graph and the interactive view the playground shows. Reads the text the way
/// <c>graph view</c> does, so both agree on formats and weights; <see cref="Analyses"/> answers questions about it.
/// </summary>
internal static class GraphPlayground
{
    /// <summary>
    /// Reads the graph text and renders its view.
    /// </summary>
    /// <param name="text">GraphML, DOT, GML, JSON Graph Format, or a CSV or TSV edge list with a header row.</param>
    /// <returns>The rendered graph, or the reason it could not be read.</returns>
    public static PlaygroundGraph Load(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        GraphDocument document;
        try
        {
            document = GraphReader.Read(text);
        }
        catch (Exception exception) when (exception is FormatException or NotSupportedException)
        {
            return PlaygroundGraph.Failed(exception.Message);
        }

        var fileName = FileName(document.Format, text);
        var weightKey = document.InferWeightAttribute();
        var options = new GraphViewOptions<string, AttributedEdge>
        {
            Title = document.GraphAttributes.TryGetValue("label", out var label) ? label : "Graph",
            EdgeWeight = weightKey is null ? null : edge => Weight(edge, weightKey),
        };

        try
        {
            var html = document.IsDirected
                ? GraphView.ToHtml(document.DirectedGraph!, options)
                : GraphView.ToHtml(document.UndirectedGraph!, options);
            return PlaygroundGraph.Loaded(document, weightKey, html, fileName);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return PlaygroundGraph.Failed(exception.Message);
        }
    }

    /// <summary>
    /// A file name whose extension makes <c>graph</c> read the text in the same format, since the tool goes by the
    /// extension first: an edge list is <c>graph.tsv</c> when its header has a tab and no comma, as the reader decides.
    /// </summary>
    private static string FileName(GraphFormat format, string text) => format switch
    {
        GraphFormat.GraphMl => "graph.graphml",
        GraphFormat.Gml => "graph.gml",
        GraphFormat.Json => "graph.json",
        GraphFormat.EdgeList => IsTabSeparated(text) ? "graph.tsv" : "graph.csv",
        _ => "graph.dot",
    };

    private static bool IsTabSeparated(string text)
    {
        var header = text.AsSpan().TrimStart('\uFEFF').TrimStart("\r\n");
        var end = header.IndexOfAny('\r', '\n');
        header = end < 0 ? header : header[..end];
        return header.Contains('\t') && !header.Contains(',');
    }

    private static double Weight(AttributedEdge edge, string key) =>
        edge.TryGetNumber(key, out var value) ? value : throw new ArgumentOutOfRangeException(nameof(edge), $"Edge {edge.Source} -> {edge.Target} has no number for '{key}'.");
}

/// <summary>
/// The playground's reading of one graph text: the graph and its view, or why it could not be read.
/// </summary>
internal sealed class PlaygroundGraph
{
    private PlaygroundGraph(GraphDocument? document, string? weightKey, string html, string? error, string fileName)
    {
        FileName = fileName;
        Document = document;
        WeightKey = weightKey;
        Html = html;
        Error = error;
    }

    /// <summary>The graph, or <see langword="null"/> when the text could not be read.</summary>
    public GraphDocument? Document { get; }

    /// <summary>The edge attribute used as weight, or <see langword="null"/> to count steps.</summary>
    public string? WeightKey { get; }

    /// <summary>The interactive view as a complete HTML document; empty when the text could not be read.</summary>
    public string Html { get; }

    /// <summary>A file name with the extension of the text's format, such as <c>graph.dot</c>, for command lines.</summary>
    public string FileName { get; }

    /// <summary>Why the text could not be read, or <see langword="null"/>.</summary>
    public string? Error { get; }

    /// <summary>The vertices in the order the text introduced them.</summary>
    public IReadOnlyList<string> Vertices => Document?.Vertices.ToList() ?? [];

    /// <summary>Creates a graph that was read.</summary>
    public static PlaygroundGraph Loaded(GraphDocument document, string? weightKey, string html, string fileName) => new(document, weightKey, html, null, fileName);

    /// <summary>Creates the result for text that could not be read.</summary>
    public static PlaygroundGraph Failed(string error) => new(null, null, string.Empty, error, "graph.dot");
}
