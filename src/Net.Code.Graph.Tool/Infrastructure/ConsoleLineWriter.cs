using System.Text;

namespace Net.Code.Graph.Tool.Infrastructure;

/// <summary>
/// A <see cref="TextWriter"/> that passes each complete line to an <see cref="IGraphToolConsole"/> method, so the
/// help and the parse errors that System.CommandLine writes reach the same console as the commands' own output.
/// </summary>
internal sealed class ConsoleLineWriter(Action<string> writeLine) : TextWriter
{
    private readonly StringBuilder _line = new();

    /// <inheritdoc />
    public override Encoding Encoding => Encoding.Unicode;

    /// <inheritdoc />
    public override void Write(char value)
    {
        if (value == '\n')
        {
            WriteBufferedLine();
            return;
        }

        _line.Append(value);
    }

    /// <summary>Passes on the text of an unfinished last line.</summary>
    public override void Flush()
    {
        if (_line.Length > 0)
        {
            WriteBufferedLine();
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Flush();
        }

        base.Dispose(disposing);
    }

    private void WriteBufferedLine()
    {
        if (_line.Length > 0 && _line[^1] == '\r')
        {
            _line.Length--;
        }

        writeLine(_line.ToString());
        _line.Clear();
    }
}
