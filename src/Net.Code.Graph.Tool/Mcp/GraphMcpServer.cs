using System.Reflection;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.Tool.Mcp;

/// <summary>The MCP server of <c>graph mcp</c>: its tools, resources and prompt over a pair of streams.</summary>
internal static class GraphMcpServer
{
    /// <summary>
    /// Serves until <paramref name="input"/> closes or <paramref name="cancellationToken"/> is cancelled. Only protocol
    /// messages are written to <paramref name="output"/>.
    /// </summary>
    public static async Task RunAsync(Stream input, Stream output, GraphMcpOptions options, IProcessRunner? processRunner = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(options);

        var tools = new GraphMcpTools(options, processRunner);
        await using var transport = new StreamServerTransport(input, output, "graph");
        await using var server = McpServer.Create(transport, CreateOptions(tools, options));
        await server.RunAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The server's description, capabilities and handlers.</summary>
    public static McpServerOptions CreateOptions(GraphMcpTools tools, GraphMcpOptions options)
    {
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(options);

        var catalog = new GraphMcpCatalog(tools.CommandTree);
        return new McpServerOptions
        {
            ServerInfo = new Implementation { Name = "graph", Title = "Net.Code.Graph", Version = Version },
            ServerInstructions =
                "Graph analysis with certified results. Give a graph as 'graph' text or a 'path' under the server's root. " +
                "Start with 'questions' and 'solve'; every result is the JSON of the matching 'graph' command, and " +
                "'verification' says whether its certificate holds. See the 'analyze-graph' prompt.",
            Capabilities = new ServerCapabilities
            {
                Tools = new ToolsCapability(),
                Resources = new ResourcesCapability(),
                Prompts = new PromptsCapability(),
            },
            Handlers = new McpServerHandlers
            {
                ListToolsHandler = (_, _) => ValueTask.FromResult(new ListToolsResult { Tools = [.. tools.Tools] }),
                CallToolHandler = async (request, cancellationToken) =>
                    await tools.CallAsync(request.Params!.Name, request.Params.Arguments, cancellationToken).ConfigureAwait(false),
                ListResourcesHandler = (_, _) => ValueTask.FromResult(new ListResourcesResult { Resources = catalog.Resources() }),
                ReadResourceHandler = (request, _) => ValueTask.FromResult(new ReadResourceResult { Contents = [catalog.Read(request.Params!.Uri)] }),
                ListPromptsHandler = (_, _) => ValueTask.FromResult(new ListPromptsResult { Prompts = [GraphMcpCatalog.Prompt()] }),
                GetPromptHandler = (request, _) => ValueTask.FromResult(GetPrompt(request.Params!, options.AllowWrite)),
            },
        };
    }

    private static GetPromptResult GetPrompt(GetPromptRequestParams request, bool canWrite)
    {
        if (request.Name != GraphMcpCatalog.PromptName)
        {
            throw new ModelContextProtocol.McpProtocolException($"There is no prompt '{request.Name}'.", ModelContextProtocol.McpErrorCode.InvalidParams);
        }

        string? Argument(string name) =>
            request.Arguments?.TryGetValue(name, out var value) == true && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        return GraphMcpCatalog.PromptResult(Argument("goal"), Argument("path"), canWrite);
    }

    private static string Version =>
        typeof(GraphMcpServer).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";
}
