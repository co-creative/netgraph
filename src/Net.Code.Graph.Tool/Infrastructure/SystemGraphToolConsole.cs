namespace Net.Code.Graph.Tool.Infrastructure;

internal sealed class SystemGraphToolConsole : IGraphToolConsole
{
    private SystemGraphToolConsole()
    {
    }

    public static SystemGraphToolConsole Instance { get; } = new();

    public TextReader Input => Console.In;

    public void WriteLine(string message) => Console.Out.WriteLine(message);

    public void WriteErrorLine(string message) => Console.Error.WriteLine(message);
}
