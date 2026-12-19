using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.Json;

namespace Net.Code.Graph.Visualization;

/// <summary>
/// Turns a graph into one self-contained, interactive HTML page.
/// </summary>
/// <remarks>
/// <para>
/// The page needs no network access and no installation: open it in any modern browser. It lays the graph out with
/// an animated force simulation and offers views for components, cycles, influence (PageRank), weak points
/// (articulation points and bridges), topological layers, the minimum spanning tree, a vertex coloring and communities
/// (Louvain). Clicking
/// a vertex sends a wave through its shortest-path tree; clicking a second vertex shows the route between them.
/// </para>
/// <para>
/// Every analysis is computed by Net.Code.Graph when the page is generated and embedded as data; the page itself only
/// draws and animates. Routes are precomputed up to <see cref="GraphViewOptions{TVertex, TEdge}.RouteVertexLimit"/>
/// vertices; <see cref="GraphViewServer"/> serves the same page with routes computed on demand, at any size. Labels
/// come from the graph and are escaped, so any vertex text is safe to embed.
/// </para>
/// </remarks>
public static class GraphView
{
    private const string DataPlaceholder = "/*GRAPH_DATA*/";
    private const string TitlePlaceholder = "<!--GRAPH_TITLE-->";

    /// <summary>
    /// Creates the HTML page for a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">Labels, weights and limits; <see langword="null"/> for defaults.</param>
    /// <returns>A complete HTML document.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An edge weight is not finite.</exception>
    /// <exception cref="ArgumentException">Two overlays have the same name, or an overlay marks a vertex or edge that the graph doesn't contain.</exception>
    public static string ToHtml<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        GraphViewOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        options ??= new();
        var indexed = ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: true, options);
        return Render(ViewModelBuilder.Build(indexed, options, live: false), options.Title);
    }

    /// <summary>
    /// Creates the HTML page for an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">Labels, weights and limits; <see langword="null"/> for defaults.</param>
    /// <returns>A complete HTML document.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An edge weight is not finite.</exception>
    /// <exception cref="ArgumentException">Two overlays have the same name, or an overlay marks a vertex or edge that the graph doesn't contain.</exception>
    public static string ToHtml<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        GraphViewOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        options ??= new();
        var indexed = ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: false, options);
        return Render(ViewModelBuilder.Build(indexed, options, live: false), options.Title);
    }

    /// <summary>
    /// Writes the HTML page for a directed graph to a file.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="path">The file to create or overwrite.</param>
    /// <param name="options">Labels, weights and limits; <see langword="null"/> for defaults.</param>
    public static void Save<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        string path,
        GraphViewOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        File.WriteAllText(path, ToHtml(graph, options));
    }

    /// <summary>
    /// Writes the HTML page for an undirected graph to a file.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="path">The file to create or overwrite.</param>
    /// <param name="options">Labels, weights and limits; <see langword="null"/> for defaults.</param>
    public static void Save<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        string path,
        GraphViewOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        File.WriteAllText(path, ToHtml(graph, options));
    }

    internal static string Render(ViewModel model, string title)
    {
        // The default encoder escapes <, >, & and quotes as \uXXXX, so no label can close the script element.
        var json = JsonSerializer.Serialize(model, ViewModelJson.Options);
        return Template.Value
            .Replace(TitlePlaceholder, WebUtility.HtmlEncode(title), StringComparison.Ordinal)
            .Replace(DataPlaceholder, json, StringComparison.Ordinal);
    }

    private static readonly Lazy<string> Template = new(() =>
    {
        using var stream = typeof(GraphView).Assembly.GetManifestResourceStream("Net.Code.Graph.Visualization.viewer.html")
            ?? throw new InvalidOperationException("The viewer template is missing from the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    internal static string FormatVertex<TVertex>(TVertex vertex) =>
        Convert.ToString(vertex, CultureInfo.InvariantCulture) ?? string.Empty;
}
