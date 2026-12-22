using System.CommandLine;
using System.CommandLine.Help;
using System.CommandLine.Parsing;
using System.Globalization;
using Net.Code.Graph.Tool.Infrastructure;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

/// <summary>
/// Builds the command tree of the <c>graph</c> tool: every command with its options, arguments, defaults and
/// descriptions. Help, completion and every check of the command surface read this tree.
/// </summary>
internal static partial class GraphCommandLine
{
    /// <summary>Builds the command tree, with actions that run on the given console, process runner and browser.</summary>
    public static RootCommand Create(IGraphToolConsole console, IProcessRunner processRunner, IBrowserLauncher browser)
    {
        ArgumentNullException.ThrowIfNull(console);
        ArgumentNullException.ThrowIfNull(processRunner);
        ArgumentNullException.ThrowIfNull(browser);

        var runtime = new GraphCli.CommandRuntime(console, processRunner, browser);
        var root = new RootCommand("View, inspect, render, convert and generate graphs, and run graph algorithms on GraphML, DOT, GML, JSON Graph Format and CSV or TSV edge-list files.")
        {
            Inspect(runtime),
            Render(runtime),
            View(runtime),
            Convert(runtime),
            Generate(runtime),
            Import(runtime),
            Run(runtime),
            Questions(runtime),
            Solve(runtime),
            Schema(runtime),
            Verify(runtime),
            Mcp(runtime),
        };
        AddInputOptions(root);
        AddVerify(root.Subcommands.Single(command => command.Name == "run"));
        AddView(root.Subcommands.Single(command => command.Name == "run"), runtime);
        ShowHelpWhenCalledAlone(root);
        return root;
    }

    private const string InputFormatName = "--input-format";

    private const string UndirectedName = "--undirected";

    private const string VerticesName = "--vertices";

    /// <summary>
    /// Gives every command that reads a graph (with <c>--input</c>, or <c>run isomorphism</c> with its two files) the
    /// <c>--input-format</c> option, which names the format where neither the file name nor the content shows it, and
    /// <c>--undirected</c>, which reads an edge list as undirected. Commands with one <c>--input</c> also get
    /// <c>--vertices</c>, the vertex table of an edge list.
    /// </summary>
    private static void AddInputOptions(Command command)
    {
        foreach (var subcommand in command.Subcommands)
        {
            AddInputOptions(subcommand);
        }

        var hasInput = command.Options.Any(option => option.Name == "--input");
        if (hasInput || command.Name == "isomorphism")
        {
            command.Add(Optional<string>(InputFormatName, "graphml, dot, gml, json or edge-list; detected from the file name or the content when left out"));
            command.Add(Flag(UndirectedName, "Read an edge list as an undirected graph; edge lists are directed by default"));
        }

        if (hasInput)
        {
            command.Add(Optional<string>(VerticesName, "The vertex table of an edge list: an 'id' column and a column per vertex attribute"));
        }
    }

    private const string VerifyName = "--verify";

    /// <summary>
    /// Gives every <c>run</c> command the <c>--verify</c> option. It shows in help only on the commands that have a
    /// checker; the others accept it, hidden, and refuse it with a hint that lists the commands that have one.
    /// </summary>
    private static void AddVerify(Command run)
    {
        foreach (var command in run.Subcommands)
        {
            var verifiable = GraphCli.VerifiableCommands.Contains($"run {command.Name}");
            command.Add(new Option<bool>(VerifyName)
            {
                Description = "Check the result with a certificate and add 'certificate' and 'verification' to the output",
                Hidden = !verifiable,
            });
        }
    }

    private static Command Inspect(GraphCli.CommandRuntime runtime) =>
        InputCommand("inspect", "Summarize graph structure and metadata.", runtime.Inspect);

    private static Command Render(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var format = WithDefault("--format", "dot");
        var output = Optional<string>("--output");
        var graphName = WithDefault("--graph-name", "G");
        var vertexLabelKey = Optional<string>("--vertex-label-key");
        var edgeLabelKey = Optional<string>("--edge-label-key");
        var layout = WithDefault("--layout", "graphviz");
        var json = JsonFlag();
        var command = new Command("render", "Render graph input to DOT, SVG, or PNG; with --layout msagl, to SVG without Graphviz.")
        {
            input, format, output, graphName, vertexLabelKey, edgeLabelKey, layout, json,
        };
        command.SetAction((parseResult, cancellationToken) => runtime.RenderAsync(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(format),
            parseResult.GetValue(output),
            parseResult.GetRequiredValue(graphName),
            parseResult.GetValue(vertexLabelKey),
            parseResult.GetValue(edgeLabelKey),
            parseResult.GetRequiredValue(layout),
            cancellationToken));
        return command;
    }

    private static Command Convert(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var to = WithDefault("--to", "dot", "dot, graphml, gml, json or edge-list");
        var output = Optional<string>("--output");
        var verticesOutput = Optional<string>("--vertices-output", "With '--to edge-list', also write the vertex table: vertex attributes and vertices without edges");
        var graphName = WithDefault("--graph-name", "G");
        var vertexLabelKey = Optional<string>("--vertex-label-key");
        var edgeLabelKey = Optional<string>("--edge-label-key");
        var json = JsonFlag();
        var command = new Command("convert", "Convert a graph to GraphML, DOT, GML, JSON Graph Format or a CSV edge list, keeping every attribute the target format can hold.")
        {
            input, to, output, verticesOutput, graphName, vertexLabelKey, edgeLabelKey, json,
        };
        command.SetAction(parseResult => runtime.Convert(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(to),
            parseResult.GetValue(output),
            parseResult.GetValue(verticesOutput),
            parseResult.GetRequiredValue(graphName),
            parseResult.GetValue(vertexLabelKey),
            parseResult.GetValue(edgeLabelKey)));
        return command;
    }

    private static Command Schema(GraphCli.CommandRuntime runtime)
    {
        var name = new Argument<string[]>("command")
        {
            Description = "The command, such as 'run shortest-path', or 'error' for the error payload",
            Arity = ArgumentArity.ZeroOrMore,
        };
        var list = Flag("--list", "List the commands that have a schema");
        var json = JsonFlag();
        var command = new Command("schema", "Print the JSON schema of a command's --json output.") { name, list, json };
        command.SetAction(parseResult => runtime.Schema(
            Invocation(parseResult),
            string.Join(' ', parseResult.GetValue(name) ?? []),
            parseResult.GetValue(list),
            CliSchemas.Names(parseResult.RootCommandResult.Command)));
        return command;
    }

    private static Command Run(GraphCli.CommandRuntime runtime)
    {
        var run = new Command("run", "Run algorithm scenarios.")
        {
            ShortestPath(runtime),
            KShortestPaths(runtime),
            Traversal(runtime),
            InputCommand("topological-sort", "Run topological sort on a directed graph.", runtime.RunTopologicalSort),
            Components(runtime),
            InputCommand("cut-vertices", "Detect articulation points on the undirected projection.", runtime.RunCutVertices),
            InputCommand("bridges", "Detect bridges on the undirected projection.", runtime.RunBridges),
            InputCommand("maximal-matching", "Compute a greedy maximal matching on the undirected projection.", runtime.RunMaximalMatching),
            InputCommand("coloring", "Compute deterministic greedy coloring on the undirected projection.", runtime.RunColoring),
            InputCommand("bipartite", "Split the undirected projection into two sides with every edge between them, or find an odd cycle.", runtime.RunBipartite),
            InputCommand("resilience", "Compute edge/vertex connectivity resilience on the undirected projection.", runtime.RunResilience),
            PageRank(runtime),
            Communities(runtime),
            InputCommand("centrality", "Compute closeness and betweenness centrality.", runtime.RunCentrality),
            Isomorphism(runtime),
        };

        foreach (var command in Reachability(runtime).Concat(Cliques(runtime)).Concat(Trees(runtime)).Concat(Heuristics(runtime)).Concat(Flows(runtime)).Concat(ExactSearches(runtime)))
        {
            run.Add(command);
        }

        ShowHelpWhenCalledAlone(run);
        return run;
    }

    private static Command ShortestPath(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var source = Required<string>("--source");
        var target = Required<string>("--target");
        var algorithm = WithDefault("--algorithm", "dijkstra");
        var weightKey = WithDefault("--weight-key", "weight");
        var heuristicKey = Optional<string>("--heuristic-key");
        var json = Flag("--json");
        var command = new Command("shortest-path", "Run shortest-path scenario on graph input.")
        {
            input, source, target, algorithm, weightKey, heuristicKey, json,
        };
        command.SetAction(parseResult => runtime.RunShortestPath(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(source),
            parseResult.GetRequiredValue(target),
            parseResult.GetRequiredValue(algorithm),
            parseResult.GetRequiredValue(weightKey),
            parseResult.GetValue(heuristicKey)));
        return command;
    }

    private static Command KShortestPaths(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var source = Required<string>("--source");
        var target = Required<string>("--target");
        var k = WithDefault("--k", 3);
        var weightKey = WithDefault("--weight-key", "weight");
        var json = Flag("--json");
        var command = new Command("k-shortest-paths", "List the k cheapest loopless paths between two vertices (Yen).")
        {
            input, source, target, k, weightKey, json,
        };
        command.SetAction((parseResult, cancellationToken) => Task.FromResult(runtime.RunKShortestPaths(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(source),
            parseResult.GetRequiredValue(target),
            parseResult.GetRequiredValue(k),
            parseResult.GetRequiredValue(weightKey),
            cancellationToken)));
        return command;
    }

    private static Command Traversal(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var start = Required<string>("--start");
        var strategy = WithDefault("--strategy", "bfs");
        var reverse = Flag("--reverse");
        var json = Flag("--json");
        var command = new Command("traversal", "Run BFS or DFS traversal from a start vertex; --reverse follows edges backwards.")
        {
            input, start, strategy, reverse, json,
        };
        command.SetAction(parseResult => runtime.RunTraversal(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(start),
            parseResult.GetRequiredValue(strategy),
            parseResult.GetValue(reverse)));
        return command;
    }

    private static Command Components(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var kind = WithDefault("--kind", "weak");
        var json = Flag("--json");
        var command = new Command("components", "Compute weakly or strongly connected components.") { input, kind, json };
        command.SetAction(parseResult => runtime.RunComponents(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(kind)));
        return command;
    }

    private static Command PageRank(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var maxIterations = WithDefault("--max-iterations", 1000);
        var damping = WithDefault("--damping", 0.85);
        var tolerance = WithDefault("--tolerance", 1e-8);
        var json = Flag("--json");
        var command = new Command("pagerank", "Compute PageRank scores.") { input, maxIterations, damping, tolerance, json };
        command.SetAction(parseResult => runtime.RunPageRank(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(maxIterations),
            parseResult.GetRequiredValue(damping),
            parseResult.GetRequiredValue(tolerance)));
        return command;
    }

    private static Command Communities(GraphCli.CommandRuntime runtime)
    {
        var input = Required<string>("--input");
        var algorithm = WithDefault("--algorithm", "louvain");
        var resolution = WithDefault("--resolution", 1d);
        var seed = Optional<int?>("--seed");
        var weightKey = Optional<string>("--weight-key");
        var json = Flag("--json");
        var command = new Command("communities", "Find communities (louvain, leiden or label-propagation) on the undirected projection.")
        {
            input, algorithm, resolution, seed, weightKey, json,
        };
        command.SetAction(parseResult => runtime.RunCommunities(
            Invocation(parseResult),
            parseResult.GetRequiredValue(input),
            parseResult.GetRequiredValue(algorithm),
            parseResult.GetRequiredValue(resolution),
            parseResult.GetValue(seed),
            parseResult.GetValue(weightKey)));
        return command;
    }

    private static Command Isomorphism(GraphCli.CommandRuntime runtime)
    {
        var first = new Argument<string>("first") { Description = "First graph file: GraphML, DOT, GML, JSON Graph Format or a CSV or TSV edge list" };
        var second = new Argument<string>("second") { Description = "Second graph file, of the same kind (directed or undirected)" };
        var json = Flag("--json");
        var command = new Command("isomorphism", "Test whether two graphs are isomorphic and print a vertex mapping.") { first, second, json };
        command.SetAction(parseResult => runtime.RunIsomorphism(
            Invocation(parseResult),
            parseResult.GetRequiredValue(first),
            parseResult.GetRequiredValue(second)));
        return command;
    }

    /// <summary>A command with only <c>--input</c> and <c>--json</c>, which most algorithm commands are.</summary>
    private static Command InputCommand(string name, string description, Func<GraphCli.Invocation, string, int> run)
    {
        var input = Required<string>("--input");
        var json = Flag("--json");
        var command = new Command(name, description) { input, json };
        command.SetAction(parseResult => run(Invocation(parseResult), parseResult.GetRequiredValue(input)));
        return command;
    }

    /// <summary>
    /// The path of the parsed command, such as <c>run shortest-path</c>, with its <c>--json</c> and <c>--verify</c>
    /// values and the options that say how to read its input.
    /// </summary>
    private static GraphCli.Invocation Invocation(ParseResult parseResult)
    {
        var options = parseResult.CommandResult.Command.Options;
        bool FlagValue(string name) =>
            options.OfType<Option<bool>>().FirstOrDefault(option => option.Name == name) is { } flag && parseResult.GetValue(flag);
        string? TextValue(string name) =>
            options.OfType<Option<string>>().FirstOrDefault(option => option.Name == name) is { } text ? parseResult.GetValue(text) : null;

        return new GraphCli.Invocation(
            GraphCli.CommandPath(parseResult.CommandResult),
            FlagValue("--json"),
            new GraphCli.InputOptions(TextValue(InputFormatName), FlagValue(UndirectedName), TextValue(VerticesName)),
            FlagValue(VerifyName));
    }

    /// <summary>A group such as <c>run</c>, typed without a command, lists its commands and exits with 0, as in 1.0.0.</summary>
    private static void ShowHelpWhenCalledAlone(Command group) =>
        group.SetAction(parseResult => new HelpAction().Invoke(parseResult));

    private static Option<bool> Flag(string name, string? description = null) => new(name) { Description = description };

    /// <summary>The <c>--json</c> flag of a command that writes a file or text, which 1.0.0 did not have.</summary>
    private static Option<bool> JsonFlag() =>
        Flag("--json", "Write one JSON object to standard output instead of text; see 'graph schema' for its shape");

    private static Option<T> Required<T>(string name, string? description = null)
    {
        var option = LastValueWins<T>(name, description);
        option.Required = true;
        return option;
    }

    private static Option<T> Optional<T>(string name, string? description = null) => LastValueWins<T>(name, description);

    /// <summary>An option that may be given more than once, one value each time, such as <c>--overlay</c>.</summary>
    private static Option<string[]> Repeatable(string name, string description) => new(name)
    {
        Description = description,
        Arity = ArgumentArity.OneOrMore,
        AllowMultipleArgumentsPerToken = false,
    };

    private static Option<T> WithDefault<T>(string name, T defaultValue, string? description = null)
    {
        var option = LastValueWins<T>(name, description);
        option.DefaultValueFactory = _ => defaultValue;
        return option;
    }

    /// <summary>
    /// An option that takes one value and, when it is given more than once, keeps the last one, as 1.0.0 did.
    /// </summary>
    private static Option<T> LastValueWins<T>(string name, string? description) => new(name)
    {
        Description = description,
        Arity = ArgumentArity.OneOrMore,
        CustomParser = result => Parse<T>(result, name),
    };

    private static T? Parse<T>(ArgumentResult result, string name)
    {
        var token = result.Tokens[^1].Value;
        var type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        object? value = null;
        if (type == typeof(string))
        {
            value = token;
        }
        else if (type == typeof(int) && int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
        {
            value = integer;
        }
        else if (type == typeof(double) && double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            value = number;
        }

        if (value is null)
        {
            result.AddError($"Cannot parse argument '{token}' for option '{name}' as expected type '{type.Name}'.");
            return default;
        }

        return (T)value;
    }
}
