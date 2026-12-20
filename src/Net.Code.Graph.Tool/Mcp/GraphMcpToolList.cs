using System.CommandLine;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using McpTool = ModelContextProtocol.Protocol.Tool;

namespace Net.Code.Graph.Tool.Mcp;

/// <summary>
/// The tools the server lists: their names, descriptions that say when to use each one, and input schemas. The
/// algorithms of <c>run</c>, the generators of <c>generate</c> and their options come from the command tree.
/// </summary>
internal static class GraphMcpToolList
{
    /// <summary>The tools; <c>view</c> only when <paramref name="allowWrite"/>.</summary>
    public static IReadOnlyList<McpTool> Create(Command run, Command generate, bool allowWrite)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(generate);

        List<McpTool> tools =
        [
            Tool(
                "questions",
                "List the graph questions this server can answer (shortest route, order, components, flow, matching and more), or show one question with its inputs and candidate algorithms. Start here when you know the problem but not the algorithm.",
                Properties(("question", Text("The key of one question, such as 'shortest-path'; leave it out to list every question"))),
                required: []),
            Tool(
                "inspect",
                "Summarize a graph: directed or not, vertex and edge counts, and its attribute keys. Use it to see what a graph holds before you choose a question.",
                Properties(GraphProperties()),
                required: []),
            Tool(
                "solve",
                "Answer a graph question in one call: measure the facts that matter, choose the algorithm by fixed rules and say why, run it, and check the result with a certificate. Prefer this to 'run' when you know the question but not the algorithm. The question keys and their inputs come from 'questions'.",
                Properties(
                [
                    ("question", Text("The key of a question from 'questions', such as 'shortest-path' or 'order'")),
                    .. GraphProperties(),
                    ("inputs", new JsonObject
                    {
                        ["type"] = "object",
                        ["description"] = "The question's inputs by name, such as { \"source\": \"a\", \"target\": \"d\" }; 'questions' lists them",
                        ["additionalProperties"] = new JsonObject { ["type"] = new JsonArray("string", "number", "boolean") },
                    }),
                    ("explainOnly", Flag("Choose the algorithm and say why, without running it")),
                    ("noVerify", Flag("Run the chosen algorithm without checking its result")),
                ]),
                required: ["question"]),
            Tool(
                "run",
                "Run one algorithm by name with its options, as 'graph run <algorithm>' does. Set 'verify' to add a certificate and its check to the result. Algorithms and their options (* required, = default):\n" + Catalogue(run),
                Properties(
                [
                    ("algorithm", Choice("The algorithm", run.Subcommands.Select(command => command.Name))),
                    .. GraphProperties(),
                    ("options", new JsonObject
                    {
                        ["type"] = "object",
                        ["description"] = "The algorithm's options by name without dashes, such as { \"source\": \"a\", \"target\": \"d\" }",
                        ["additionalProperties"] = new JsonObject { ["type"] = new JsonArray("string", "number", "boolean", "array") },
                    }),
                    ("verify", Flag("Check the result with a certificate; adds 'certificate' and 'verification' to the result")),
                    ("secondPath", Text("For 'isomorphism': the second graph's file, under the server's root")),
                ]),
                required: ["algorithm"]),
            Tool(
                "verify",
                "Check a result that 'run' returned with verify against the graph, with the library's checkers, without trusting the result's own 'verification' and without running the algorithm again. Use it to check another agent's answer.",
                Properties(
                [
                    .. GraphProperties(),
                    ("payload", new JsonObject { ["type"] = "object", ["description"] = "The result object to check, as 'run' returned it with verify. A 'solve' result has no certificate: run its 'choice.runCommand' with verify and check that" }),
                    ("options", new JsonObject
                    {
                        ["type"] = "object",
                        ["description"] = "The options the run used: 'weight-key' (default weight) and 'capacity-key' (default capacity)",
                        ["properties"] = new JsonObject { ["weight-key"] = Text("The weight attribute"), ["capacity-key"] = Text("The capacity attribute") },
                        ["additionalProperties"] = false,
                    }),
                ]),
                required: ["payload"]),
            Tool(
                "convert",
                "Convert a graph to GraphML, DOT, GML, JSON Graph Format or a CSV edge list and return the text. Nothing is written.",
                Properties(
                [
                    .. GraphProperties(),
                    ("to", Choice("The format to write", ["graphml", "dot", "gml", "json", "edge-list"])),
                    ("graphName", Text("The graph's name in DOT; G by default")),
                    ("vertexLabelKey", Text("The vertex attribute to use as the DOT label")),
                    ("edgeLabelKey", Text("The edge attribute to use as the DOT label")),
                ]),
                required: ["to"]),
            Tool(
                "generate",
                "Generate a standard or random graph and return it as DOT text, to try an algorithm or build a test case. Generators and their options:\n" + Catalogue(generate),
                Properties(
                    ("kind", Choice("The generator", generate.Subcommands.Select(command => command.Name))),
                    ("options", new JsonObject
                    {
                        ["type"] = "object",
                        ["description"] = "The generator's options by name without dashes, such as { \"vertices\": 6 }",
                        ["additionalProperties"] = new JsonObject { ["type"] = new JsonArray("string", "number", "boolean") },
                    })),
                required: ["kind"]),
            Tool(
                "schema",
                "Return the JSON schema of a result: of a command such as 'run shortest-path', or 'error' for the error result. Without a command, list the names that have one.",
                Properties(("command", Text("The command, such as 'run shortest-path', or 'error'"))),
                required: []),
        ];

        if (allowWrite)
        {
            tools.Add(Tool(
                "view",
                "Write an interactive HTML view of the graph, with results drawn over it, for the human to open: routes, components, flows and more. An existing file is replaced only with 'force'.",
                Properties(
                [
                    .. GraphProperties(),
                    ("output", Text("The page to write, under the server's root, such as 'graph.html'")),
                    ("overlays", new JsonObject
                    {
                        ["type"] = "array",
                        ["description"] = "Results of 'run' or 'solve' to draw over the graph",
                        ["items"] = new JsonObject { ["type"] = "object" },
                    }),
                    ("title", Text("The page title")),
                    ("weightKey", Text("The edge attribute the view's routes use as weight")),
                    ("vertexLabelKey", Text("The vertex attribute to show as the label")),
                    ("force", Flag("Replace the page when it exists")),
                ]),
                required: ["output"],
                readOnly: false));
        }

        return tools;
    }

    /// <summary>
    /// The commands of a group with their options, one per line, such as
    /// <c>shortest-path: source*, target*, algorithm=dijkstra</c>.
    /// </summary>
    private static string Catalogue(Command group) =>
        string.Join('\n', group.Subcommands.Select(command =>
            $"- {command.Name}: {string.Join(", ", GraphMcpTools.ToolOptions(command).Select(Describe))}"));

    private static string Describe(Option option)
    {
        var name = option.Name[2..];
        if (option.Required)
        {
            return name + "*";
        }

        return option.HasDefaultValue && option.GetDefaultValue() is { } value and not false
            ? $"{name}={Convert.ToString(value, CultureInfo.InvariantCulture)}"
            : name;
    }

    /// <summary>The properties that name a graph: its text or its path, its format, and whether an edge list is undirected.</summary>
    private static (string Name, JsonObject Schema)[] GraphProperties() =>
    [
        ("graph", Text("The graph as text: GraphML, DOT, GML, JSON Graph Format or a CSV or TSV edge list; or give 'path'")),
        ("path", Text("A graph file under the server's root; or give 'graph'")),
        ("format", Choice("The format of the graph, when its content or file name does not show it", ["graphml", "dot", "gml", "json", "edge-list"])),
        ("undirected", Flag("Read an edge list as undirected; edge lists are directed by default")),
    ];

    private static JsonObject Properties(params (string Name, JsonObject Schema)[] properties) =>
        new(properties.Select(property => KeyValuePair.Create(property.Name, (JsonNode?)property.Schema)));

    private static JsonObject Text(string description) => new() { ["type"] = "string", ["description"] = description };

    private static JsonObject Flag(string description) => new() { ["type"] = "boolean", ["description"] = description };

    private static JsonObject Choice(string description, IEnumerable<string> values) => new()
    {
        ["type"] = "string",
        ["description"] = description,
        ["enum"] = new JsonArray([.. values.Select(value => (JsonNode)value)]),
    };

    private static McpTool Tool(string name, string description, JsonObject properties, string[] required, bool readOnly = true)
    {
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["required"] = new JsonArray([.. required.Select(field => (JsonNode)field)]),
            ["additionalProperties"] = false,
        };
        return new McpTool
        {
            Name = name,
            Description = description,
            InputSchema = Element(schema),
            Annotations = new ToolAnnotations { ReadOnlyHint = readOnly, DestructiveHint = !readOnly, OpenWorldHint = false },
        };
    }

    private static JsonElement Element(JsonObject node)
    {
        using var document = JsonDocument.Parse(node.ToJsonString());
        return document.RootElement.Clone();
    }
}
