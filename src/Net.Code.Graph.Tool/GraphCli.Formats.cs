using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>The formats the tool reads and writes, by the names <c>--input-format</c> and <c>--to</c> take.</summary>
    private static readonly GraphFormatName[] FormatNames =
    [
        new("graphml", GraphFormat.GraphMl, "graphml"),
        new("dot", GraphFormat.Dot, "dot"),
        new("gml", GraphFormat.Gml, "gml"),
        new("json", GraphFormat.Json, "json"),
        new("edge-list", GraphFormat.EdgeList, "csv"),
    ];

    /// <summary>The names of <see cref="FormatNames"/> as a sentence, such as <c>graphml, dot, gml, json or edge-list</c>.</summary>
    private static string FormatList { get; } =
        string.Join(", ", FormatNames.SkipLast(1).Select(name => name.Name)) + " or " + FormatNames[^1].Name;

    /// <summary>The format an option names, such as <c>--input-format edge-list</c>; <c>gv</c> is DOT.</summary>
    /// <exception cref="CliException">The name is not a format of the tool.</exception>
    private static GraphFormatName ParseFormat(string name, string option)
    {
        var key = name.ToLowerInvariant() == "gv" ? "dot" : name.ToLowerInvariant();
        return FormatNames.FirstOrDefault(format => format.Name == key)
            ?? throw CliException.Usage($"Unknown format '{name}' for '{option}'. Use {FormatList}.");
    }

    /// <summary>
    /// What an edge list loses of a graph: a sentence naming the vertices with attributes and the vertices without
    /// edges, or <see langword="null"/> when the edge list holds the whole graph.
    /// </summary>
    private static string? EdgeListLoss(GraphDocument graph)
    {
        var withAttributes = graph.Vertices.Where(vertex => graph.VertexAttributes.GetValueOrDefault(vertex)?.Count > 0).ToArray();
        var endpoints = graph.Edges.SelectMany(edge => new[] { edge.Source, edge.Target }).ToHashSet(StringComparer.Ordinal);
        var isolated = graph.Vertices.Where(vertex => !endpoints.Contains(vertex)).ToArray();
        if (withAttributes.Length == 0 && isolated.Length == 0)
        {
            return null;
        }

        var lost = new List<string>();
        if (withAttributes.Length > 0)
        {
            lost.Add($"the attributes of {Sample(withAttributes)}");
        }

        if (isolated.Length > 0)
        {
            lost.Add($"the vertices without edges {Sample(isolated)}");
        }

        return $"Warning: the edge list leaves out {string.Join(" and ", lost)}; add '--vertices-output <file>' to write them to a vertex table.";

        static string Sample(string[] vertices) =>
            string.Join(", ", vertices.Take(5).Select(vertex => $"'{vertex}'")) + (vertices.Length > 5 ? $" and {vertices.Length - 5} more" : string.Empty);
    }

    /// <summary>How a command reads its graph input.</summary>
    /// <param name="Format">The value of <c>--input-format</c>, or <see langword="null"/> to detect the format.</param>
    /// <param name="Undirected">Whether <c>--undirected</c> was given, which reads an edge list as undirected.</param>
    /// <param name="Vertices">The vertex table of an edge list that <c>--vertices</c> names, or <see langword="null"/>.</param>
    internal sealed record InputOptions(string? Format, bool Undirected, string? Vertices);

    /// <summary>A format by the name the options take, with the extension of the files the tool writes in it.</summary>
    private sealed record GraphFormatName(string Name, GraphFormat Format, string Extension);

    internal sealed partial class CommandRuntime
    {
        /// <summary>
        /// Reads the graph from a file, or from standard input when the path is <c>-</c>, in the <c>--input-format</c>
        /// format, or else the format the file name or the content shows. An edge list is read with the
        /// <c>--undirected</c> and <c>--vertices</c> options, which no other format takes.
        /// </summary>
        private GraphDocument LoadGraph(Invocation invocation, string inputPath)
        {
            var (graph, format) = ReadGraph(invocation.Input, inputPath);
            if (format != GraphFormat.EdgeList && (invocation.Input.Undirected || invocation.Input.Vertices is not null))
            {
                throw EdgeListOptionError(invocation.Input, format);
            }

            _lastGraph = (graph, inputPath);
            return graph;
        }

        /// <summary>
        /// Reads the two graphs of <c>run isomorphism</c>; <c>--undirected</c> applies to whichever of them is an edge
        /// list, and is a usage error when neither is.
        /// </summary>
        private (GraphDocument First, GraphDocument Second) LoadGraphPair(Invocation invocation, string firstPath, string secondPath)
        {
            var (first, firstFormat) = ReadGraph(invocation.Input, firstPath);
            var (second, secondFormat) = ReadGraph(invocation.Input, secondPath);
            if (invocation.Input.Undirected && firstFormat != GraphFormat.EdgeList && secondFormat != GraphFormat.EdgeList)
            {
                throw EdgeListOptionError(invocation.Input, firstFormat);
            }

            return (first, second);
        }

        private static CliException EdgeListOptionError(InputOptions options, GraphFormat format) =>
            CliException.Usage(
                $"'{(options.Undirected ? "--undirected" : "--vertices")}' applies to an edge list only; the input is " +
                $"{FormatNames.Single(name => name.Format == format).Name}, which states its own vertices and direction.");

        /// <summary>Reads a graph and the format it was read in; the edge-list options apply when it is an edge list.</summary>
        private (GraphDocument Graph, GraphFormat Format) ReadGraph(InputOptions options, string inputPath)
        {
            var named = options.Format is null ? (GraphFormat?)null : ParseFormat(options.Format, "--input-format").Format;
            var (text, fileName) = IsStandardInput(inputPath)
                ? (_console.Input.ReadToEnd(), null)
                : ReadInputFile(inputPath, "--input");
            var format = named ?? DetectFormat(text, fileName);
            if (format != GraphFormat.EdgeList)
            {
                options = options with { Undirected = false, Vertices = null };
            }

            var vertices = options.Vertices is null ? null : ReadInputFile(options.Vertices, "--vertices").Text;
            try
            {
                var graph = format switch
                {
                    GraphFormat.EdgeList when vertices is not null => GraphReader.ReadEdgeList(text, vertices, directed: !options.Undirected),
                    GraphFormat.EdgeList => GraphReader.ReadEdgeList(text, directed: !options.Undirected),
                    _ => GraphReader.Read(text, format),
                };
                return (graph, format);
            }
            catch (FormatException exception)
            {
                // An error in the vertex table names its line there; the location of an error payload is in the input.
                var inVertexTable = exception.Message.StartsWith("Vertex table", StringComparison.Ordinal);
                throw new CliException(CliErrorCode.GraphParseError, exception.Message)
                {
                    Location = inVertexTable ? null : FindErrorLocation(exception, text),
                };
            }
        }

        /// <summary>Reads a file an option names; a missing file is a usage error.</summary>
        private static (string Text, string FileName) ReadInputFile(string path, string option)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw CliException.Usage($"Option '{option}' must be a non-empty path.");
            }

            var fileName = Path.GetFullPath(path);
            if (!File.Exists(fileName))
            {
                throw CliException.Usage($"Input file was not found: {fileName}");
            }

            return (File.ReadAllText(fileName), fileName);
        }

        /// <summary>
        /// The format the file name or the content shows. Text from standard input whose format can't be detected is a
        /// usage error, because <c>--input-format</c> fixes it; an unknown file stays a parse error, as in 1.0.0.
        /// </summary>
        private static GraphFormat DetectFormat(string text, string? fileName)
        {
            try
            {
                return GraphReader.DetectFormat(text, fileName);
            }
            catch (NotSupportedException exception) when (fileName is null)
            {
                throw CliException.Usage(exception.Message, CliHints.InputFormat);
            }
        }
    }
}
