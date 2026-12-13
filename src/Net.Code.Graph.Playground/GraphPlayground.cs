using System.Globalization;
using System.Text;
using Net.Code.Graph.Formats;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.Playground;

/// <summary>
/// Turns graph text into everything the playground shows: the interactive view, a shortest path and the C# that builds
/// the same graph. Reads the text the way <c>graph view</c> does, so both agree on formats and weights.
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
            document = GraphDocumentReader.Read(text);
        }
        catch (Exception exception) when (exception is FormatException or NotSupportedException)
        {
            return PlaygroundGraph.Failed(exception.Message);
        }

        var weightKey = document.InferWeightKey();
        var options = new GraphViewOptions<string, AttributedEdge>
        {
            Title = document.GraphData.TryGetValue("label", out var label) ? label : "Graph",
            EdgeWeight = weightKey is null ? null : edge => Weight(edge, weightKey),
        };

        try
        {
            var html = document.IsDirected
                ? GraphView.ToHtml(document.DirectedGraph!, options)
                : GraphView.ToHtml(document.UndirectedGraph!, options);
            return PlaygroundGraph.Loaded(document, weightKey, html);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return PlaygroundGraph.Failed(exception.Message);
        }
    }

    /// <summary>
    /// Finds the shortest path between two vertices, by weight when the graph has weights and by steps otherwise.
    /// </summary>
    /// <returns>The path as text, such as <c>A -&gt; B (cost 2)</c>, or a sentence saying there is none.</returns>
    public static string DescribeShortestPath(PlaygroundGraph graph, string source, string target)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var document = graph.Document ?? throw new ArgumentException("The graph could not be read.", nameof(graph));
        var key = graph.WeightKey;
        try
        {
            object? path = (document.IsDirected, key) switch
            {
                (true, null) => document.DirectedGraph!.ShortestPath(source, target),
                (true, _) => document.DirectedGraph!.ShortestPath(source, target, edge => Weight(edge, key)),
                (false, null) => document.UndirectedGraph!.ShortestPath(source, target),
                (false, _) => document.UndirectedGraph!.ShortestPath(source, target, edge => Weight(edge, key)),
            };
            return path?.ToString() ?? $"There is no path from {source} to {target}.";
        }
        catch (ArgumentException exception)
        {
            // Dijkstra rejects negative weights; graph view still draws such graphs through Bellman-Ford.
            return exception.ParamName is null ? exception.Message : exception.Message.Replace($" (Parameter '{exception.ParamName}')", string.Empty, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Writes C# that builds the same graph with Net.Code.Graph and asks for the same shortest path.
    /// </summary>
    public static string ToCSharp(PlaygroundGraph graph, string source, string target)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var document = graph.Document ?? throw new ArgumentException("The graph could not be read.", nameof(graph));
        var weighted = graph.WeightKey is not null;
        var create = document.IsDirected ? "CreateDirected" : "CreateUndirected";

        var code = new StringBuilder();
        code.AppendLine("using Net.Code.Graph;");
        if (weighted)
        {
            code.AppendLine("using Net.Code.Graph.Abstractions;");
        }

        code.AppendLine();
        code.AppendLine(CultureInfo.InvariantCulture, $"var graph = Graph.{create}<{(weighted ? "string, Link" : "string")}>(");
        code.AppendLine("[");
        foreach (var edge in document.Edges)
        {
            var weight = weighted ? ", " + Weight(edge, graph.WeightKey!).ToString("R", CultureInfo.InvariantCulture) : string.Empty;
            code.AppendLine(CultureInfo.InvariantCulture, $"    new({Literal(edge.Source)}, {Literal(edge.Target)}{weight}),");
        }

        code.AppendLine("]);");
        var connected = document.Edges.SelectMany(edge => new[] { edge.Source, edge.Target }).ToHashSet(StringComparer.Ordinal);
        foreach (var vertex in document.Vertices.Where(vertex => !connected.Contains(vertex)))
        {
            code.AppendLine(CultureInfo.InvariantCulture, $"graph.AddVertex({Literal(vertex)});");
        }

        code.AppendLine();
        code.AppendLine(CultureInfo.InvariantCulture, $"var path = graph.ShortestPath({Literal(source)}, {Literal(target)}{(weighted ? ", link => link.Weight" : string.Empty)});");
        code.AppendLine("Console.WriteLine(path);");
        if (weighted)
        {
            code.AppendLine();
            code.AppendLine("record Link(string Source, string Target, double Weight) : IEdge<string>;");
        }

        return code.ToString();
    }

    private static double Weight(AttributedEdge edge, string key) =>
        edge.TryGetNumber(key, out var value) ? value : throw new ArgumentOutOfRangeException(nameof(edge), $"Edge {edge.Source} -> {edge.Target} has no number for '{key}'.");

    private static string Literal(string value) =>
        "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal) + "\"";
}

/// <summary>
/// The playground's reading of one graph text: the graph and its view, or why it could not be read.
/// </summary>
internal sealed class PlaygroundGraph
{
    private PlaygroundGraph(GraphDocument? document, string? weightKey, string html, string? error)
    {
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

    /// <summary>Why the text could not be read, or <see langword="null"/>.</summary>
    public string? Error { get; }

    /// <summary>The vertices in the order the text introduced them.</summary>
    public IReadOnlyList<string> Vertices => Document?.Vertices.ToList() ?? [];

    public static PlaygroundGraph Loaded(GraphDocument document, string? weightKey, string html) => new(document, weightKey, html, null);

    public static PlaygroundGraph Failed(string error) => new(null, null, string.Empty, error);
}
