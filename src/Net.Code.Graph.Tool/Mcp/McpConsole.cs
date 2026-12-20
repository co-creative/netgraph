using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.Tool.Mcp;

/// <summary>The console of a command that a tool call runs: standard input from the call, output and errors collected.</summary>
internal sealed class McpConsole(string? input) : IGraphToolConsole
{
    public TextReader Input { get; } = input is null ? TextReader.Null : new StringReader(input);

    public List<string> OutputLines { get; } = [];

    public List<string> ErrorLines { get; } = [];

    public void WriteLine(string message) => OutputLines.Add(message);

    public void WriteErrorLine(string message) => ErrorLines.Add(message);
}

/// <summary>A browser that is never opened: the server writes pages, and the client shows them.</summary>
internal sealed class NoBrowser : IBrowserLauncher
{
    public static NoBrowser Instance { get; } = new();

    public bool TryOpen(string path) => false;
}
