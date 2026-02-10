namespace Net.Code.Graph.Tool.Infrastructure;

internal interface IGraphToolConsole
{
    void WriteLine(string message);

    void WriteErrorLine(string message);
}
