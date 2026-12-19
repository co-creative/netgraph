using Net.Code.Graph.Tool.Infrastructure;

namespace Net.Code.Graph.UnitTests.Tooling;

internal sealed class RecordingConsole : IGraphToolConsole
{
    public TextReader Input { get; init; } = TextReader.Null;

    public List<string> OutputLines { get; } = [];

    public List<string> ErrorLines { get; } = [];

    public string OutputText => string.Join(Environment.NewLine, OutputLines);

    public string ErrorText => string.Join(Environment.NewLine, ErrorLines);

    public void WriteLine(string message) => OutputLines.Add(message);

    public void WriteErrorLine(string message) => ErrorLines.Add(message);
}

internal sealed class FakeProcessRunner : IProcessRunner
{
    public List<Invocation> Invocations { get; } = [];

    public Func<string, IReadOnlyList<string>, CancellationToken, Task<ProcessRunResult>> OnRunAsync { get; set; } =
        static (_, _, _) => Task.FromResult(new ProcessRunResult(0, string.Empty, string.Empty));

    public async Task<ProcessRunResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken = default)
    {
        Invocations.Add(new Invocation(fileName, arguments.ToArray()));
        return await OnRunAsync(fileName, arguments, cancellationToken).ConfigureAwait(false);
    }
}

internal sealed record Invocation(
    string FileName,
    IReadOnlyList<string> Arguments);

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"net-code-graph-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string GetPath(string relativePath) => System.IO.Path.Combine(Path, relativePath);

    public string WriteFile(string relativePath, string contents)
    {
        var fullPath = GetPath(relativePath);
        var directory = System.IO.Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(fullPath, contents);
        return fullPath;
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

/// <summary>Completes <see cref="Opened"/> with the address the command asks to open.</summary>
internal sealed class SignallingBrowser : IBrowserLauncher
{
    private readonly TaskCompletionSource<string> _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<string> Opened => _opened.Task;

    public bool TryOpen(string path)
    {
        _opened.TrySetResult(path);
        return true;
    }
}

internal sealed class RecordingBrowser : IBrowserLauncher
{
    public List<string> Opened { get; } = [];

    public bool Succeeds { get; init; } = true;

    public bool TryOpen(string path)
    {
        if (Succeeds)
        {
            Opened.Add(path);
        }

        return Succeeds;
    }
}
