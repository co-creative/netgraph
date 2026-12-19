using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static Command Generate(GraphCli.CommandRuntime runtime)
    {
        var generate = new Command("generate", "Generate a standard or random graph as DOT.")
        {
            WithDirection(
                "path",
                "Vertices 0 to n-1 in a line.",
                runtime,
                vertices => () => GraphGenerators.Path(vertices),
                vertices => () => GraphGenerators.DirectedPath(vertices)),
            WithDirection(
                "cycle",
                "A path closed into a ring.",
                runtime,
                vertices => () => GraphGenerators.Cycle(vertices),
                vertices => () => GraphGenerators.DirectedCycle(vertices)),
            Undirected("complete", "Every pair of vertices joined.", runtime, vertices => () => GraphGenerators.Complete(vertices)),
            Undirected("star", "Vertex 0 joined to every other vertex.", runtime, vertices => () => GraphGenerators.Star(vertices)),
            Undirected(
                "grid",
                "A rows-by-columns grid; the vertex in row r and column c is r*columns+c.",
                runtime,
                "--rows",
                "--columns",
                (rows, columns) => () => GraphGenerators.Grid(rows, columns)),
            Undirected(
                "complete-bipartite",
                "Every left vertex joined to every right vertex.",
                runtime,
                "--left",
                "--right",
                (left, right) => () => GraphGenerators.CompleteBipartite(left, right)),
            Undirected(
                "balanced-tree",
                "A tree in which every vertex above the leaves has the same number of children.",
                runtime,
                "--branching",
                "--height",
                (branching, height) => () => GraphGenerators.BalancedTree(branching, height)),
            ErdosRenyi(runtime),
            RandomDag(runtime),
            BarabasiAlbert(runtime),
            WattsStrogatz(runtime),
        };
        ShowHelpWhenCalledAlone(generate);
        return generate;
    }

    /// <summary>A generator of <c>--vertices</c> vertices that writes a directed graph with <c>--directed</c>.</summary>
    private static Command WithDirection(
        string name,
        string description,
        GraphCli.CommandRuntime runtime,
        Func<int, Func<UndirectedGraph<int, Edge<int>>>> undirected,
        Func<int, Func<DirectedAdjacencyGraph<int, Edge<int>>>> directed)
    {
        var vertices = Required<int>("--vertices");
        var isDirected = Flag("--directed");
        var (output, graphName, json) = OutputOptions();
        var command = new Command(name, description) { vertices, isDirected, output, graphName, json };
        command.SetAction(parseResult => parseResult.GetValue(isDirected)
            ? runtime.Generate(Invocation(parseResult), directed(parseResult.GetRequiredValue(vertices)), parseResult.GetValue(output), parseResult.GetRequiredValue(graphName))
            : runtime.Generate(Invocation(parseResult), undirected(parseResult.GetRequiredValue(vertices)), parseResult.GetValue(output), parseResult.GetRequiredValue(graphName)));
        return command;
    }

    /// <summary>A generator of <c>--vertices</c> vertices.</summary>
    private static Command Undirected(
        string name,
        string description,
        GraphCli.CommandRuntime runtime,
        Func<int, Func<UndirectedGraph<int, Edge<int>>>> generate)
    {
        var vertices = Required<int>("--vertices");
        var (output, graphName, json) = OutputOptions();
        var command = new Command(name, description) { vertices, output, graphName, json };
        command.SetAction(parseResult => runtime.Generate(
            Invocation(parseResult),
            generate(parseResult.GetRequiredValue(vertices)),
            parseResult.GetValue(output),
            parseResult.GetRequiredValue(graphName)));
        return command;
    }

    /// <summary>A generator with two sizes, such as the rows and columns of a grid.</summary>
    private static Command Undirected(
        string name,
        string description,
        GraphCli.CommandRuntime runtime,
        string firstName,
        string secondName,
        Func<int, int, Func<UndirectedGraph<int, Edge<int>>>> generate)
    {
        var first = Required<int>(firstName);
        var second = Required<int>(secondName);
        var (output, graphName, json) = OutputOptions();
        var command = new Command(name, description) { first, second, output, graphName, json };
        command.SetAction(parseResult => runtime.Generate(
            Invocation(parseResult),
            generate(parseResult.GetRequiredValue(first), parseResult.GetRequiredValue(second)),
            parseResult.GetValue(output),
            parseResult.GetRequiredValue(graphName)));
        return command;
    }

    private static Command ErdosRenyi(GraphCli.CommandRuntime runtime)
    {
        var vertices = Required<int>("--vertices");
        var probability = Required<double>("--probability");
        var directed = Flag("--directed");
        var seed = Optional<int?>("--seed");
        var (output, graphName, json) = OutputOptions();
        var command = new Command(
            "erdos-renyi",
            "A random graph in which each pair of vertices is joined with the given probability.")
        {
            vertices, probability, directed, seed, output, graphName, json,
        };
        command.SetAction(parseResult =>
        {
            var count = parseResult.GetRequiredValue(vertices);
            var p = parseResult.GetRequiredValue(probability);
            var s = parseResult.GetValue(seed);
            return parseResult.GetValue(directed)
                ? runtime.Generate(Invocation(parseResult), () => GraphGenerators.RandomDirected(count, p, s), parseResult.GetValue(output), parseResult.GetRequiredValue(graphName))
                : runtime.Generate(Invocation(parseResult), () => GraphGenerators.ErdosRenyi(count, p, s), parseResult.GetValue(output), parseResult.GetRequiredValue(graphName));
        });
        return command;
    }

    private static Command RandomDag(GraphCli.CommandRuntime runtime)
    {
        var vertices = Required<int>("--vertices");
        var probability = Required<double>("--probability");
        var seed = Optional<int?>("--seed");
        var (output, graphName, json) = OutputOptions();
        var command = new Command(
            "random-dag",
            "A random directed acyclic graph: edges only from a lower to a higher vertex.")
        {
            vertices, probability, seed, output, graphName, json,
        };
        command.SetAction(parseResult => runtime.Generate(
            Invocation(parseResult),
            () => GraphGenerators.RandomDag(parseResult.GetRequiredValue(vertices), parseResult.GetRequiredValue(probability), parseResult.GetValue(seed)),
            parseResult.GetValue(output),
            parseResult.GetRequiredValue(graphName)));
        return command;
    }

    private static Command BarabasiAlbert(GraphCli.CommandRuntime runtime)
    {
        var vertices = Required<int>("--vertices");
        var edgesPerVertex = Required<int>("--edges-per-vertex");
        var seed = Optional<int?>("--seed");
        var (output, graphName, json) = OutputOptions();
        var command = new Command(
            "barabasi-albert",
            "A random scale-free graph: each new vertex joins vertices that already have many edges.")
        {
            vertices, edgesPerVertex, seed, output, graphName, json,
        };
        command.SetAction(parseResult => runtime.Generate(
            Invocation(parseResult),
            () => GraphGenerators.BarabasiAlbert(parseResult.GetRequiredValue(vertices), parseResult.GetRequiredValue(edgesPerVertex), parseResult.GetValue(seed)),
            parseResult.GetValue(output),
            parseResult.GetRequiredValue(graphName)));
        return command;
    }

    private static Command WattsStrogatz(GraphCli.CommandRuntime runtime)
    {
        var vertices = Required<int>("--vertices");
        var neighbors = Required<int>("--neighbors");
        var rewiring = Required<double>("--rewiring");
        var seed = Optional<int?>("--seed");
        var (output, graphName, json) = OutputOptions();
        var command = new Command(
            "watts-strogatz",
            "A random small-world graph: a ring of near neighbors with some edges moved at random.")
        {
            vertices, neighbors, rewiring, seed, output, graphName, json,
        };
        command.SetAction(parseResult => runtime.Generate(
            Invocation(parseResult),
            () => GraphGenerators.WattsStrogatz(
                parseResult.GetRequiredValue(vertices),
                parseResult.GetRequiredValue(neighbors),
                parseResult.GetRequiredValue(rewiring),
                parseResult.GetValue(seed)),
            parseResult.GetValue(output),
            parseResult.GetRequiredValue(graphName)));
        return command;
    }

    /// <summary>
    /// Every generator writes to <c>--output</c>, or to standard output, as a DOT graph named <c>--graph-name</c>, and
    /// with <c>--json</c> as a JSON object.
    /// </summary>
    private static (Option<string> Output, Option<string> GraphName, Option<bool> Json) OutputOptions() =>
        (Optional<string>("--output"), WithDefault("--graph-name", "G"), JsonFlag());
}
