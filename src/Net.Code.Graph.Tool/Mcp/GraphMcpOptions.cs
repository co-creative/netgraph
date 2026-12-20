namespace Net.Code.Graph.Tool.Mcp;

/// <summary>What the MCP server of <c>graph mcp</c> may do: the files it may touch and the cost of one call.</summary>
/// <param name="Root">The directory every path resolves against; a path outside it is refused.</param>
/// <param name="AllowWrite">Whether the <c>view</c> tool may write a page; without it the server writes no file.</param>
/// <param name="MaxVertices">The most vertices a graph may have; a larger one is refused before any algorithm runs.</param>
/// <param name="Timeout">How long one call may run before it returns an error.</param>
internal sealed record GraphMcpOptions(string Root, bool AllowWrite, int MaxVertices, TimeSpan Timeout)
{
    /// <summary>The default of <c>--max-vertices</c>.</summary>
    public const int DefaultMaxVertices = 100_000;

    /// <summary>The default of <c>--timeout</c>, in seconds.</summary>
    public const double DefaultTimeoutSeconds = 30;
}
