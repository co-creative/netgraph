namespace Net.Code.Graph.Tool.Infrastructure;

internal interface IGraphToolConsole
{
    /// <summary>Standard input, which <c>--input -</c> reads the graph from.</summary>
    TextReader Input { get; }

    void WriteLine(string message);

    void WriteErrorLine(string message);
}
