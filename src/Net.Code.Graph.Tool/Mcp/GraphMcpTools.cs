using System.CommandLine;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Infrastructure;
using static Net.Code.Graph.Tool.GraphCli;
using McpTool = ModelContextProtocol.Protocol.Tool;

namespace Net.Code.Graph.Tool.Mcp;

/// <summary>
/// The tools of the MCP server. Each one runs the <c>graph</c> command it mirrors, in this process and with
/// <c>--json</c>, and returns that command's payload as its result, so the server and the command line cannot disagree.
/// The tool list, the algorithms and their options are read from the command tree.
/// </summary>
internal sealed class GraphMcpTools
{
    /// <summary>The options of a command that a tool sets itself, or that would read or write files on its own.</summary>
    private static readonly HashSet<string> ReservedOptions = new(StringComparer.Ordinal)
    {
        "input", "input-format", "undirected", "json", "verify", "view", "output", "no-open", "live", "vertices-output",
    };

    private static readonly string[] FormatNames = ["graphml", "dot", "gml", "json", "edge-list"];

    private readonly GraphMcpOptions _options;
    private readonly McpFileAccess _files;
    private readonly IProcessRunner _processRunner;
    private readonly Command _root;
    private readonly Command _run;
    private readonly Command _generate;

    /// <summary>Creates the tools for the given limits and root.</summary>
    /// <exception cref="DirectoryNotFoundException">The root does not exist.</exception>
    public GraphMcpTools(GraphMcpOptions options, IProcessRunner? processRunner = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _files = new McpFileAccess(options.Root);
        _processRunner = processRunner ?? new SystemProcessRunner();
        _root = GraphCommandLine.Create(new McpConsole(null), _processRunner, NoBrowser.Instance);
        _run = _root.Subcommands.Single(command => command.Name == "run");
        _generate = _root.Subcommands.Single(command => command.Name == "generate");
        Tools = CreateTools();
    }

    /// <summary>The tools, with <c>view</c> only when writing is allowed.</summary>
    public IReadOnlyList<McpTool> Tools { get; }

    /// <summary>The command tree the tools are built from.</summary>
    public Command CommandTree => _root;

    /// <summary>For tests: awaited inside the time limit before each command runs, with the call's token.</summary>
    internal Func<CancellationToken, Task>? BeforeRun { get; init; }

    /// <summary>
    /// Runs a tool. An input, graph or algorithm error is a result with <c>isError</c> and the command's error payload;
    /// an unknown tool is a protocol error.
    /// </summary>
    public async Task<CallToolResult> CallAsync(string name, IDictionary<string, JsonElement>? arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (Tools.All(tool => tool.Name != name))
        {
            throw new McpProtocolException($"There is no tool '{name}'.", McpErrorCode.InvalidParams);
        }

        var call = new Call(name, arguments ?? new Dictionary<string, JsonElement>());
        try
        {
            return name switch
            {
                "questions" => await RunCliAsync(call, "questions", ["questions", .. Optional(call.Text("question")), "--json"], null, cancellationToken).ConfigureAwait(false),
                "inspect" => await InspectAsync(call, cancellationToken).ConfigureAwait(false),
                "solve" => await SolveAsync(call, cancellationToken).ConfigureAwait(false),
                "run" => await RunAsync(call, cancellationToken).ConfigureAwait(false),
                "verify" => await VerifyAsync(call, cancellationToken).ConfigureAwait(false),
                "convert" => await ConvertAsync(call, cancellationToken).ConfigureAwait(false),
                "generate" => await GenerateAsync(call, cancellationToken).ConfigureAwait(false),
                "schema" => await SchemaAsync(call, cancellationToken).ConfigureAwait(false),
                "view" => await ViewAsync(call, cancellationToken).ConfigureAwait(false),
                _ => throw new InvalidOperationException($"The tool '{name}' has no handler."),
            };
        }
        catch (ToolInputException exception)
        {
            return Result(ErrorJson(exception.Command ?? call.Command, exception.Code, exception.Message, exception.Hint), isError: true);
        }
    }

    private Task<CallToolResult> InspectAsync(Call call, CancellationToken cancellationToken)
    {
        call.Command = "inspect";
        var graph = ReadGraph(call, standardInputOnly: false);
        return RunCliAsync(call, "inspect", ["inspect", .. graph.Words, "--json"], graph.StandardInput, cancellationToken);
    }

    private Task<CallToolResult> SolveAsync(Call call, CancellationToken cancellationToken)
    {
        call.Command = "solve";
        var question = call.RequiredText("question");
        var graph = ReadGraph(call, standardInputOnly: false);
        List<string> words = ["solve", question, .. graph.Words];
        if (call.Object("inputs") is { } inputs)
        {
            foreach (var input in inputs.EnumerateObject())
            {
                words.AddRange(["--" + input.Name, Scalar(input.Value, $"inputs.{input.Name}")]);
            }
        }

        if (call.Flag("explainOnly"))
        {
            words.Add("--explain-only");
        }

        if (call.Flag("noVerify"))
        {
            words.Add("--no-verify");
        }

        return RunCliAsync(call, "solve", [.. words, "--json"], graph.StandardInput, cancellationToken);
    }

    private Task<CallToolResult> RunAsync(Call call, CancellationToken cancellationToken)
    {
        call.Command = "run";
        var algorithm = call.RequiredText("algorithm");
        var command = _run.Subcommands.FirstOrDefault(subcommand => subcommand.Name == algorithm)
            ?? throw ToolInputException.Usage(
                $"There is no algorithm '{algorithm}'.",
                $"The algorithms: {string.Join(", ", _run.Subcommands.Select(subcommand => subcommand.Name))}.");
        call.Command = "run " + algorithm;

        GraphWords graph;
        if (algorithm == "isomorphism")
        {
            var first = ReadGraph(call, standardInputOnly: false);
            var second = ResolvePath(call.RequiredText("secondPath"), "secondPath");
            graph = first with { Words = [first.Words[1], second, .. first.Words.Skip(2)] };
        }
        else
        {
            graph = ReadGraph(call, standardInputOnly: false);
        }

        List<string> words = ["run", algorithm, .. graph.Words, .. OptionWords(command, call.Object("options"), call.Command)];
        if (call.Flag("verify"))
        {
            words.Add("--verify");
        }

        return RunCliAsync(call, call.Command, [.. words, "--json"], graph.StandardInput, cancellationToken);
    }

    private Task<CallToolResult> VerifyAsync(Call call, CancellationToken cancellationToken)
    {
        call.Command = "verify";
        var payload = call.Object("payload")
            ?? throw ToolInputException.Usage("Give the result to check as 'payload': the JSON object 'run' or 'solve' returned.");
        var graph = ReadGraph(call, standardInputOnly: false);
        var verify = _root.Subcommands.Single(command => command.Name == "verify");
        var options = call.Object("options");
        string Option(string name)
        {
            if (options is { } given && given.TryGetProperty(name, out var value))
            {
                return Scalar(value, $"options.{name}");
            }

            return (string)verify.Options.Single(option => option.Name == "--" + name).GetDefaultValue()!;
        }

        if (options is { } named && named.EnumerateObject().Select(property => property.Name).FirstOrDefault(name => name is not ("weight-key" or "capacity-key")) is { } unknown)
        {
            throw ToolInputException.Usage($"'{unknown}' is not an option of 'verify'.", "Its options: weight-key, capacity-key.");
        }

        var invocation = new Invocation("verify", Json: true, new InputOptions(graph.Format, graph.Undirected, null));
        var (weightKey, capacityKey) = (Option("weight-key"), Option("capacity-key"));
        var text = payload.GetRawText();
        return ExecuteAsync(
            call,
            graph.StandardInput,
            (console, _) => Task.FromResult(new CommandRuntime(console, _processRunner, NoBrowser.Instance)
                .VerifyPayloadText(invocation, graph.Words[1], text, weightKey, capacityKey)),
            cancellationToken);
    }

    private Task<CallToolResult> ConvertAsync(Call call, CancellationToken cancellationToken)
    {
        call.Command = "convert";
        var graph = ReadGraph(call, standardInputOnly: true);
        List<string> words = ["convert", .. graph.Words, "--to", call.RequiredText("to")];
        foreach (var (argument, option) in (ReadOnlySpan<(string, string)>)[("graphName", "--graph-name"), ("vertexLabelKey", "--vertex-label-key"), ("edgeLabelKey", "--edge-label-key")])
        {
            if (call.Text(argument) is { } value)
            {
                words.AddRange([option, value]);
            }
        }

        return RunCliAsync(call, "convert", [.. words, "--json"], graph.StandardInput, cancellationToken);
    }

    private Task<CallToolResult> GenerateAsync(Call call, CancellationToken cancellationToken)
    {
        call.Command = "generate";
        var kind = call.RequiredText("kind");
        var command = _generate.Subcommands.FirstOrDefault(subcommand => subcommand.Name == kind)
            ?? throw ToolInputException.Usage(
                $"There is no generator '{kind}'.",
                $"The generators: {string.Join(", ", _generate.Subcommands.Select(subcommand => subcommand.Name))}.");
        call.Command = "generate " + kind;
        var options = call.Object("options");
        if (EstimatedVertices(options) is { } vertices && vertices > _options.MaxVertices)
        {
            throw TooLarge(vertices);
        }

        return RunCliAsync(call, call.Command, ["generate", kind, .. OptionWords(command, options, call.Command), "--json"], null, cancellationToken);
    }

    private Task<CallToolResult> SchemaAsync(Call call, CancellationToken cancellationToken)
    {
        call.Command = "schema";
        string[] words = call.Text("command") is { } name ? ["schema", .. name.Split(' ', StringSplitOptions.RemoveEmptyEntries)] : ["schema", "--list"];
        return RunCliAsync(call, "schema", [.. words, "--json"], null, cancellationToken);
    }

    private async Task<CallToolResult> ViewAsync(Call call, CancellationToken cancellationToken)
    {
        call.Command = "view";
        var graph = ReadGraph(call, standardInputOnly: false);
        var output = ResolvePath(call.RequiredText("output"), "output");
        if (File.Exists(output) && !call.Flag("force"))
        {
            throw ToolInputException.Usage($"The file '{output}' already exists.", "Pass 'force': true to replace it, or name another 'output'.");
        }

        List<string> words = ["view", .. graph.Words, "--output", output, "--no-open"];
        foreach (var (argument, option) in (ReadOnlySpan<(string, string)>)[("title", "--title"), ("weightKey", "--weight-key"), ("vertexLabelKey", "--vertex-label-key")])
        {
            if (call.Text(argument) is { } value)
            {
                words.AddRange([option, value]);
            }
        }

        // The overlays are payloads the client holds; the view command reads them from files, so they are written next
        // to the page for the time of the call. Writing is allowed here, or this tool would not be listed.
        var overlays = new List<string>();
        try
        {
            if (call.Array("overlays") is { } payloads)
            {
                foreach (var payload in payloads.EnumerateArray())
                {
                    var file = Path.Combine(Path.GetTempPath(), $"graph-mcp-overlay-{Guid.NewGuid():N}.json");
                    await File.WriteAllTextAsync(file, payload.GetRawText(), cancellationToken).ConfigureAwait(false);
                    overlays.Add(file);
                    words.AddRange(["--overlay", file]);
                }
            }

            return await RunCliAsync(call, "view", [.. words, "--json"], graph.StandardInput, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            overlays.ForEach(File.Delete);
        }
    }

    /// <summary>
    /// The words that name a call's graph for a command, and the text it reads from standard input: <c>--input -</c>
    /// with the text for <c>graph</c>, or the resolved file for <c>path</c>. With <paramref name="standardInputOnly"/> a
    /// file is read here and passed as text, so that a command such as <c>convert</c> writes no file next to it. A graph
    /// with more vertices than the limit is refused here, before any algorithm runs.
    /// </summary>
    private GraphWords ReadGraph(Call call, bool standardInputOnly)
    {
        var text = call.Text("graph");
        var path = call.Text("path");
        if ((text is null) == (path is null))
        {
            throw ToolInputException.Usage(
                text is null ? "Give the graph as 'graph' text or as a 'path'." : "Give the graph as 'graph' text or as a 'path', not both.",
                "Use 'graph' for text the client holds, 'path' for a file under the server's root.");
        }

        var format = call.Text("format");
        if (format is not null && !FormatNames.Contains(format, StringComparer.OrdinalIgnoreCase))
        {
            throw ToolInputException.Usage($"Unknown format '{format}'.", $"Use {string.Join(", ", FormatNames)}.");
        }

        var undirected = call.Flag("undirected");
        string? fileName = null;
        if (path is not null)
        {
            fileName = ResolvePath(path, "path");
            if (!File.Exists(fileName))
            {
                throw ToolInputException.Usage($"Input file was not found: {fileName}");
            }

            text = File.ReadAllText(fileName);
        }

        var detected = format is null ? Detect(text!, fileName) : ParseFormat(format);
        if (detected is { } known && CountVertices(text!, known, undirected) is { } vertices && vertices > _options.MaxVertices)
        {
            throw TooLarge(vertices);
        }

        var useStandardInput = fileName is null || standardInputOnly;
        var formatName = format ?? (useStandardInput && fileName is not null && detected is { } fromFile ? FormatName(fromFile) : null);
        List<string> words = ["--input", useStandardInput ? "-" : fileName!];
        if (formatName is not null)
        {
            words.AddRange(["--input-format", formatName]);
        }

        if (undirected)
        {
            words.Add("--undirected");
        }

        return new GraphWords(words, useStandardInput ? text : null, formatName, undirected);
    }

    /// <summary>A path under the root, or a usage error that says it is outside the root.</summary>
    private string ResolvePath(string path, string argument) =>
        _files.TryResolve(path)
            ?? throw ToolInputException.Usage(
                $"The {argument} '{path}' is outside the root '{_files.Root}'.",
                "Name a file under the root the server was started with ('graph mcp --root').");

    private ToolInputException TooLarge(long vertices) =>
        ToolInputException.Usage(
            $"The graph has {vertices.ToString(CultureInfo.InvariantCulture)} vertices, more than the server allows ({_options.MaxVertices.ToString(CultureInfo.InvariantCulture)}).",
            "Start the server with a larger '--max-vertices', or run the 'graph' command line on this graph.");

    /// <summary>Runs a command line in this process within the time limit, and returns its payload.</summary>
    private Task<CallToolResult> RunCliAsync(Call call, string command, string[] arguments, string? standardInput, CancellationToken cancellationToken)
    {
        call.Command = command;
        return ExecuteAsync(
            call,
            standardInput,
            (console, token) => GraphCli.RunAsync(arguments, console, _processRunner, token, NoBrowser.Instance),
            cancellationToken);
    }

    /// <summary>
    /// Runs a command within the time limit. The command gets a token that the client's cancellation and the time limit
    /// both cancel; an algorithm that does not take a token runs on, and the call returns at the limit all the same.
    /// </summary>
    private async Task<CallToolResult> ExecuteAsync(
        Call call,
        string? standardInput,
        Func<IGraphToolConsole, CancellationToken, Task<int>> command,
        CancellationToken cancellationToken)
    {
        var console = new McpConsole(standardInput);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(_options.Timeout);

        // Read once: the source is disposed when the call returns at the limit, which can be before the work starts.
        var token = limit.Token;
        int exitCode;
        try
        {
            var work = Task.Run(
                async () =>
                {
                    if (BeforeRun is { } beforeRun)
                    {
                        await beforeRun(token).ConfigureAwait(false);
                    }

                    return await command(console, token).ConfigureAwait(false);
                },
                CancellationToken.None);
            exitCode = await work.WaitAsync(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Result(
                ErrorJson(
                    call.Command,
                    CliErrorCode.RuntimeError,
                    $"The call ran longer than the time limit of {_options.Timeout.TotalSeconds.ToString(CultureInfo.InvariantCulture)} seconds.",
                    "Start the server with a longer '--timeout', or ask about a smaller graph."),
                isError: true);
        }

        var output = string.Join('\n', console.OutputLines);
        if (output.Length == 0)
        {
            var code = Enum.IsDefined((CliErrorCode)exitCode) ? (CliErrorCode)exitCode : CliErrorCode.UsageError;
            var message = console.ErrorLines.Count > 0 ? string.Join(Environment.NewLine, console.ErrorLines) : $"'{call.Command}' wrote no result.";
            return Result(ErrorJson(call.Command, code, message, null), isError: true);
        }

        return Result(output, isError: exitCode != 0);
    }

    private static CallToolResult Result(string json, bool isError)
    {
        using var document = JsonDocument.Parse(json);
        return new CallToolResult
        {
            StructuredContent = document.RootElement.Clone(),
            Content = [new TextContentBlock { Text = json }],
            IsError = isError,
        };
    }

    /// <summary>
    /// The words of the options a client gives a command as an object, such as <c>{ "source": "a", "k": 3 }</c>: each
    /// a visible option of the command that the tool does not set itself.
    /// </summary>
    private static List<string> OptionWords(Command command, JsonElement? options, string commandPath)
    {
        var words = new List<string>();
        if (options is not { } given)
        {
            return words;
        }

        foreach (var property in given.EnumerateObject())
        {
            var option = ToolOptions(command).FirstOrDefault(candidate => candidate.Name == "--" + property.Name)
                ?? throw ToolInputException.Usage(
                    $"'{property.Name}' is not an option of '{commandPath}'.",
                    $"Its options: {string.Join(", ", ToolOptions(command).Select(candidate => candidate.Name[2..]))}.");
            if (option is Option<bool>)
            {
                if (property.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                {
                    throw ToolInputException.Usage($"'{property.Name}' of '{commandPath}' is true or false.");
                }

                if (property.Value.ValueKind == JsonValueKind.True)
                {
                    words.Add(option.Name);
                }
            }
            else if (property.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in property.Value.EnumerateArray())
                {
                    words.AddRange([option.Name, Scalar(item, property.Name)]);
                }
            }
            else
            {
                words.AddRange([option.Name, Scalar(property.Value, property.Name)]);
            }
        }

        return words;
    }

    /// <summary>The options of a command that a client may give a tool.</summary>
    /// <remarks>A command that reads a graph has <c>--vertices</c> for an edge list's vertex table, a file; a generator has it for a count.</remarks>
    internal static IEnumerable<Option> ToolOptions(Command command)
    {
        var readsGraph = command.Options.Any(option => option.Name == "--input");
        return command.Options.Where(option =>
            !option.Hidden &&
            option.Name.StartsWith("--", StringComparison.Ordinal) &&
            !ReservedOptions.Contains(option.Name[2..]) &&
            !(readsGraph && option.Name == "--vertices"));
    }

    private static string Scalar(JsonElement value, string name) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString()!,
        JsonValueKind.Number => value.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => throw ToolInputException.Usage($"'{name}' must be a string, a number or true or false."),
    };

    /// <summary>The number of vertices a generator's options ask for, where the options say it.</summary>
    private static long? EstimatedVertices(JsonElement? options)
    {
        if (options is not { ValueKind: JsonValueKind.Object } given)
        {
            return null;
        }

        long? Number(string name) => given.TryGetProperty(name, out var value) && value.TryGetInt64(out var number) ? number : null;
        if (Number("vertices") is { } vertices)
        {
            return vertices;
        }

        if (Number("rows") is { } rows && Number("columns") is { } columns)
        {
            return rows * columns;
        }

        if (Number("left") is { } left && Number("right") is { } right)
        {
            return left + right;
        }

        if (Number("branching") is { } branching && Number("height") is { } height)
        {
            long total = 0;
            long level = 1;
            for (var depth = 0; depth <= height && total <= int.MaxValue; depth++)
            {
                total += level;
                level = Math.Min(level * Math.Max(branching, 1), int.MaxValue);
            }

            return total;
        }

        return null;
    }

    private static GraphFormat? Detect(string text, string? fileName)
    {
        try
        {
            return GraphReader.DetectFormat(text, fileName);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    private static int? CountVertices(string text, GraphFormat format, bool undirected)
    {
        try
        {
            return (format == GraphFormat.EdgeList ? GraphReader.ReadEdgeList(text, directed: !undirected) : GraphReader.Read(text, format)).VertexCount;
        }
        catch (Exception exception) when (exception is FormatException or NotSupportedException or ArgumentException)
        {
            // The command reports the error, with its location.
            return null;
        }
    }

    private static GraphFormat ParseFormat(string name) => name.ToLowerInvariant() switch
    {
        "graphml" => GraphFormat.GraphMl,
        "dot" => GraphFormat.Dot,
        "gml" => GraphFormat.Gml,
        "json" => GraphFormat.Json,
        _ => GraphFormat.EdgeList,
    };

    private static string FormatName(GraphFormat format) => format switch
    {
        GraphFormat.GraphMl => "graphml",
        GraphFormat.Dot => "dot",
        GraphFormat.Gml => "gml",
        GraphFormat.Json => "json",
        _ => "edge-list",
    };

    private static IEnumerable<string> Optional(string? word) => word is null ? [] : [word];

    private IReadOnlyList<McpTool> CreateTools() => GraphMcpToolList.Create(_run, _generate, _options.AllowWrite);

    /// <summary>The words that name a call's graph, the text for standard input, and how to read it.</summary>
    private sealed record GraphWords(IReadOnlyList<string> Words, string? StandardInput, string? Format, bool Undirected);

    /// <summary>The arguments of one call, and the command it runs, which names it in error payloads.</summary>
    private sealed class Call(string tool, IDictionary<string, JsonElement> arguments)
    {
        public string Command { get; set; } = tool;

        public string? Text(string name) => Get(name) switch
        {
            null => null,
            { ValueKind: JsonValueKind.String } value => value.GetString(),
            _ => throw ToolInputException.Usage($"'{name}' must be a string."),
        };

        public string RequiredText(string name) =>
            Text(name) is { Length: > 0 } value ? value : throw ToolInputException.Usage($"'{name}' is required.");

        public bool Flag(string name) => Get(name) switch
        {
            null => false,
            { ValueKind: JsonValueKind.True } => true,
            { ValueKind: JsonValueKind.False } => false,
            _ => throw ToolInputException.Usage($"'{name}' must be true or false."),
        };

        public JsonElement? Object(string name) => Get(name) switch
        {
            null => null,
            { ValueKind: JsonValueKind.Object } value => value,
            _ => throw ToolInputException.Usage($"'{name}' must be an object."),
        };

        public JsonElement? Array(string name) => Get(name) switch
        {
            null => null,
            { ValueKind: JsonValueKind.Array } value => value,
            _ => throw ToolInputException.Usage($"'{name}' must be an array."),
        };

        private JsonElement? Get(string name) =>
            arguments.TryGetValue(name, out var value) && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined) ? value : null;
    }

    /// <summary>A tool call that cannot become a command line; it is returned as the command's error payload.</summary>
    private sealed class ToolInputException(CliErrorCode code, string message, string? hint) : Exception(message)
    {
        public CliErrorCode Code { get; } = code;

        public string? Hint { get; } = hint;

        public string? Command { get; init; }

        public static ToolInputException Usage(string message, string? hint = null) => new(CliErrorCode.UsageError, message, hint);
    }
}
