using System.Text;

namespace Net.Code.Graph.Tool.Infrastructure;

internal sealed class SystemGraphToolConsole : IGraphToolConsole
{
    private readonly Lazy<TextReader> _input =
        new(() => new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)));

    private SystemGraphToolConsole()
    {
    }

    public static SystemGraphToolConsole Instance { get; } = new();

    /// <summary>
    /// Standard input, decoded as UTF-8 like graph files (or by its byte order mark), not with the console code page,
    /// which would garble vertex names outside ASCII on Windows.
    /// </summary>
    public TextReader Input => _input.Value;

    public void WriteLine(string message) => Console.Out.WriteLine(message);

    public void WriteErrorLine(string message) => Console.Error.WriteLine(message);
}
