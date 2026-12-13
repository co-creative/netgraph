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
    /// <param name="text">GraphML, DOT or GML.</param>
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

        var fileName = GraphReader.DetectFormat(text) switch
        {
            GraphFormat.GraphMl => "graph.graphml",
            GraphFormat.Gml => "graph.gml",
            _ => "graph.dot",
        };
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
