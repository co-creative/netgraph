using System.CommandLine;
using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    /// <summary><c>mcp</c>: runs the Model Context Protocol server over standard input and output.</summary>
    private static Command Mcp(GraphCli.CommandRuntime runtime)
    {
        var root = WithDefault("--root", ".", "The directory the server may read graphs from (and, with --allow-write, write views to); paths outside it are refused");
        var allowWrite = Flag("--allow-write", "Offer the 'view' tool, which writes HTML pages under the root; without it nothing is written");
        var maxVertices = WithDefault("--max-vertices", GraphMcpOptions.DefaultMaxVertices, "The most vertices a graph may have");
        var timeout = WithDefault("--timeout", GraphMcpOptions.DefaultTimeoutSeconds, "The most seconds one tool call may take");
        var command = new Command(
            "mcp",
            "Run a Model Context Protocol (MCP) server over standard input and output, for agent hosts such as Claude Code and VS Code, until standard input closes.")
        {
            root, allowWrite, maxVertices, timeout,
        };
        command.SetAction((parseResult, cancellationToken) => runtime.ServeMcpAsync(
            parseResult.GetRequiredValue(root),
            parseResult.GetValue(allowWrite),
            parseResult.GetRequiredValue(maxVertices),
            parseResult.GetRequiredValue(timeout),
            cancellationToken));
        return command;
    }
}
