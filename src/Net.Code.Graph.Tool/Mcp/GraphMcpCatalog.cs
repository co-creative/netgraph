using System.CommandLine;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool.Mcp;

/// <summary>
/// The resources and the prompt of the MCP server: the command-line reference, the question catalogue, the JSON
/// schema of every result and the page on checking results, and the <c>analyze-graph</c> prompt.
/// </summary>
internal sealed class GraphMcpCatalog(Command commandTree)
{
    /// <summary>The address of the command-line reference.</summary>
    public const string CliReferenceUri = "graph://docs/cli";

    /// <summary>The address of the question catalogue.</summary>
    public const string CatalogueUri = "graph://catalog/questions";

    /// <summary>The address of the page on checking results.</summary>
    public const string CheckingResultsUri = "graph://docs/checking-results";

    /// <summary>The start of the address of a schema, followed by its file name, such as <c>run-shortest-path.json</c>.</summary>
    public const string SchemaUriPrefix = "graph://schemas/";

    /// <summary>The name of the prompt.</summary>
    public const string PromptName = "analyze-graph";

    /// <summary>The resources: the three documents, then a schema per command that writes a result.</summary>
    public IList<Resource> Resources() =>
    [
        new Resource
        {
            Uri = CliReferenceUri,
            Name = "graph-cli",
            Title = "The graph command line",
            Description = "Every command and option of the 'graph' tool, which the tools of this server mirror.",
            MimeType = "text/markdown",
        },
        new Resource
        {
            Uri = CatalogueUri,
            Name = "questions",
            Title = "Question catalogue",
            Description = "The graph questions 'solve' answers, with their inputs, candidate algorithms and the rules that choose one.",
            MimeType = "application/json",
        },
        new Resource
        {
            Uri = CheckingResultsUri,
            Name = "checking-results",
            Title = "Checking results",
            Description = "What a certificate proves for each algorithm, and how to read a verification.",
            MimeType = "text/markdown",
        },
        .. CliSchemas.Names(commandTree).Select(name => new Resource
        {
            Uri = SchemaUriPrefix + CliSchemas.FileName(name),
            Name = "schema " + name,
            Description = name == CliSchemas.ErrorName ? "The JSON schema of the error result." : $"The JSON schema of the result of '{name}'.",
            MimeType = "application/schema+json",
        }),
    ];

    /// <summary>The text of a resource.</summary>
    /// <exception cref="McpProtocolException">There is no resource at <paramref name="uri"/>.</exception>
    public TextResourceContents Read(string uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        var (text, mimeType) = uri switch
        {
            CliReferenceUri => (Embedded("docs/GRAPH_CLI.md"), "text/markdown"),
            CatalogueUri => (Embedded("questions.json"), "application/json"),
            CheckingResultsUri => (Embedded("docs/CHECKING_RESULTS.md"), "text/markdown"),
            _ when uri.StartsWith(SchemaUriPrefix, StringComparison.Ordinal) &&
                   CliSchemas.Names(commandTree).FirstOrDefault(name => SchemaUriPrefix + CliSchemas.FileName(name) == uri) is { } name =>
                (CliSchemas.ToText(CliSchemas.Generate(name)), "application/schema+json"),
            _ => throw new McpProtocolException($"There is no resource '{uri}'.", McpErrorCode.ResourceNotFound),
        };
        return new TextResourceContents { Uri = uri, MimeType = mimeType, Text = text };
    }

    /// <summary>The prompt, with its one optional argument.</summary>
    public static Prompt Prompt() => new()
    {
        Name = PromptName,
        Title = "Analyze a graph",
        Description = "Answer a question about a graph the way this server is meant to be used: choose the question, solve, read the reasons, check the verification, and show the view.",
        Arguments =
        [
            new PromptArgument { Name = "goal", Description = "What the human wants to know about the graph", Required = false },
            new PromptArgument { Name = "path", Description = "The graph file, under the server's root", Required = false },
        ],
    };

    /// <summary>The prompt's message for the given goal and graph.</summary>
    public static GetPromptResult PromptResult(string? goal, string? path, bool canWrite)
    {
        var graph = path is null ? "the graph" : $"the graph in '{path}'";
        var view = canWrite
            ? "6. Call 'view' with the graph and the result as an overlay, and give the human the page it wrote, so they can see the answer on the graph."
            : "6. The server cannot write files; tell the human they can see the result on the graph with 'graph view <file> --overlay <result.json>'.";
        var text = $"""
            Analyze {graph}{(goal is null ? "." : $" to answer: {goal}")}

            1. Call 'inspect' to see what the graph holds: directed or not, its size and its attributes (weights, capacities).
            2. Call 'questions' and choose the question that matches the goal; read its inputs.
            3. Call 'solve' with that question, the graph and the inputs. Read 'choice.reasons': they say which facts of the graph chose the algorithm, and 'rejected' says why the others were not used.
            4. Read 'verification'. When 'valid' is true, say what its 'claim' proves (optimal, feasible or witnessed). When it is false, report the violations and do not present the result as an answer.
            5. If you need an algorithm or option that 'solve' does not choose, call 'run' with 'verify' set, and check the result the same way. Another agent's result can be checked with 'verify' without running the algorithm again.
            {view}

            Answer in plain words: the result, why this algorithm, and what the check proves.
            """;
        return new GetPromptResult
        {
            Description = "Analyze a graph with the graph tools",
            Messages = [new PromptMessage { Role = Role.User, Content = new TextContentBlock { Text = text } }],
        };
    }

    private static string Embedded(string name)
    {
        using var stream = typeof(GraphMcpCatalog).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The tool has no embedded '{name}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
