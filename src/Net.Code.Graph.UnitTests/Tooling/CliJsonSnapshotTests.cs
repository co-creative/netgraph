using System.CommandLine;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// The <c>--json</c> output of <c>inspect</c> and every <c>run</c> command on the sample graphs of the documentation,
/// compared with approved files under <c>Tooling/JsonSnapshots</c>. The payloads are part of the 1.0 surface: review
/// every difference, and only then regenerate with <c>UPDATE_CLI_JSON_SNAPSHOTS=1</c>.
/// </summary>
public sealed class CliJsonSnapshotTests
{
    private const string GraphMl = """
        <?xml version="1.0" encoding="UTF-8"?>
        <graphml xmlns="http://graphml.graphdrawing.org/xmlns">
          <key id="weight" for="edge" attr.name="weight" attr.type="double"/>
          <key id="label" for="node" attr.name="label" attr.type="string"/>
          <key id="owner" for="graph" attr.name="owner" attr.type="string"/>
          <graph id="G" edgedefault="directed">
            <data key="owner">team</data>
            <node id="A"><data key="label">Start</data></node>
            <node id="B"/>
            <edge source="A" target="B"><data key="weight">2.5</data></edge>
          </graph>
        </graphml>
        """;

    private const string Tree = """
        digraph Tree {
          Root -> Left;
          Root -> Right;
          Left -> LeftLeaf;
          Left -> MiddleLeaf;
          Right -> RightLeaf;
        }
        """;

    private const string NegativeCycle = "digraph { a -> b [weight=1]; b -> c [weight=-3]; c -> a [weight=1]; }";

    private const string FirstPath = "graph { Zed -- Amy; Amy -- Bob; }";

    private const string SecondPath = "graph { x -- y; y -- z; }";

    /// <summary>Each case: a snapshot name and the command line, with sample files named by their file name.</summary>
    public static IEnumerable<(string, string)> Cases { get; } =
    [
        ( "inspect-dot", "inspect --input route-map.dot" ),
        ( "inspect-graphml", "inspect --input sample.graphml" ),
        ( "shortest-path-dijkstra", "run shortest-path --input route-map.dot --source A --target F" ),
        ( "shortest-path-bidirectional", "run shortest-path --input route-map.dot --source A --target F --algorithm bidirectional" ),
        ( "shortest-path-bellman-ford", "run shortest-path --input route-map.dot --source A --target F --algorithm bellman-ford" ),
        ( "shortest-path-astar", "run shortest-path --input route-map.dot --source A --target F --algorithm astar --heuristic-key h" ),
        ( "shortest-path-unreachable", "run shortest-path --input dependency-dag.dot --source Persistence --target WebApp" ),
        ( "k-shortest-paths", "run k-shortest-paths --input route-map.dot --source A --target F --k 3" ),
        ( "traversal-bfs", "run traversal --input social-network.dot --start Alice" ),
        ( "traversal-dfs", "run traversal --input social-network.dot --start Alice --strategy dfs" ),
        ( "traversal-reverse", "run traversal --input dependency-dag.dot --start Persistence --reverse" ),
        ( "topological-sort", "run topological-sort --input dependency-dag.dot" ),
        ( "topological-sort-cycle", "run topological-sort --input walks-and-cycles.dot" ),
        ( "components-weak", "run components --input flights.dot" ),
        ( "components-strong", "run components --input walks-and-cycles.dot --kind strong" ),
        ( "cut-vertices", "run cut-vertices --input cut-vertex-bridge.dot" ),
        ( "bridges", "run bridges --input cut-vertex-bridge.dot" ),
        ( "maximal-matching", "run maximal-matching --input matching-bipartite.dot" ),
        ( "coloring", "run coloring --input social-network.dot" ),
        ( "resilience", "run resilience --input social-network.dot" ),
        ( "pagerank", "run pagerank --input route-map.dot" ),
        ( "communities", "run communities --input social-network.dot --seed 1" ),
        ( "centrality", "run centrality --input social-network.dot" ),
        ( "isomorphism", "run isomorphism types-complete-k4.dot types-complete-k4.dot" ),
        ( "isomorphism-renamed", "run isomorphism first-path.dot second-path.dot" ),
        ( "condensation", "run condensation --input walks-and-cycles.dot" ),
        ( "transitive-closure", "run transitive-closure --input dependency-dag.dot" ),
        ( "transitive-reduction", "run transitive-reduction --input dependency-dag.dot" ),
        ( "eulerian", "run eulerian --input walks-and-cycles.dot" ),
        ( "cliques", "run cliques --input types-complete-k4.dot" ),
        ( "cliques-maximum", "run cliques --input types-complete-k4.dot --maximum" ),
        ( "vertex-cover", "run vertex-cover --input cut-vertex-bridge.dot" ),
        ( "lowest-common-ancestor", "run lowest-common-ancestor --input tree.dot --root Root --first LeftLeaf --second MiddleLeaf" ),
        ( "lowest-common-ancestor-none", "run lowest-common-ancestor --input tree.dot --root Left --first LeftLeaf --second RightLeaf" ),
        ( "random-walk", "run random-walk --input social-network.dot --start Alice --seed 3" ),
        ( "random-walk-vanishing", "run random-walk --input social-network.dot --start Alice --seed 3 --vanishing-factor 0" ),
        ( "random-walk-round-robin", "run random-walk --input social-network.dot --start Alice --round-robin" ),
        ( "random-tree", "run random-tree --input social-network.dot --seed 3" ),
        ( "trail-cover", "run trail-cover --input social-network.dot" ),
        ( "merge-paths", "run merge-paths --input services.dot --keep-key entry" ),
        ( "tour", "run tour --input city-routes.dot --weight-key weight" ),
        ( "minimum-coloring", "run minimum-coloring --input social-network.dot --verify" ),
        ( "hamiltonian-cycle", "run hamiltonian-cycle --input types-complete-k4.dot" ),
        ( "optimal-tour", "run optimal-tour --input city-routes.dot --weight-key weight" ),
        ( "bisection", "run bisection --input social-network.dot --seed 1" ),
        ( "bipartite", "run bipartite --input matching-bipartite.dot" ),
        ( "bipartite-odd-cycle-verify", "run bipartite --input walks-and-cycles.dot --verify" ),
        ( "bipartite-verify", "run bipartite --input matching-bipartite.dot --verify" ),
        ( "shortest-path-dijkstra-verify", "run shortest-path --input route-map.dot --source A --target F --verify" ),
        ( "shortest-path-astar-verify", "run shortest-path --input route-map.dot --source A --target F --algorithm astar --heuristic-key h --verify" ),
        ( "shortest-path-bellman-ford-verify", "run shortest-path --input route-map.dot --source A --target F --algorithm bellman-ford --verify" ),
        ( "topological-sort-verify", "run topological-sort --input dependency-dag.dot --verify" ),
        ( "topological-sort-cycle-verify", "run topological-sort --input walks-and-cycles.dot --verify" ),
        ( "components-strong-verify", "run components --input walks-and-cycles.dot --kind strong --verify" ),
        ( "maximal-matching-verify", "run maximal-matching --input matching-bipartite.dot --verify" ),
        ( "coloring-verify", "run coloring --input social-network.dot --verify" ),
        ( "isomorphism-renamed-verify", "run isomorphism first-path.dot second-path.dot --verify" ),
        ( "max-flow", "run max-flow --input flow-network.dot --source Warehouse --target Store" ),
        ( "spanning-tree", "run spanning-tree --input city-routes.dot" ),
        ( "spanning-tree-prim", "run spanning-tree --input city-routes.dot --algorithm prim" ),
        ( "bipartite-matching", "run bipartite-matching --input matching-bipartite.dot" ),
        ( "all-pairs", "run all-pairs --input route-map.dot" ),
        ( "all-pairs-johnson", "run all-pairs --input route-map.dot --algorithm johnson" ),
        ( "assignment", "run assignment --matrix workers-jobs.csv" ),
        ( "assignment-maximize", "run assignment --matrix workers-jobs.csv --maximize" ),
        ( "max-flow-verify", "run max-flow --input flow-network.dot --source Warehouse --target Store --verify" ),
        ( "spanning-tree-verify", "run spanning-tree --input city-routes.dot --verify" ),
        ( "bipartite-matching-verify", "run bipartite-matching --input matching-bipartite.dot --verify" ),
        ( "all-pairs-verify", "run all-pairs --input route-map.dot --verify" ),
        ( "all-pairs-negative-cycle-verify", "run all-pairs --input negative-cycle.dot --verify" ),
        ( "assignment-verify", "run assignment --matrix workers-jobs.csv --verify" ),
    ];

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Json_output_matches_the_approved_snapshot(string name, string commandLine)
    {
        using var temp = new TempDirectory();
        var args = Arguments(commandLine, temp);
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync([.. args, "--json"], console, new FakeProcessRunner(), browser: new RecordingBrowser());

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(console.ErrorLines).IsEmpty();
        var actual = console.OutputText.ReplaceLineEndings("\n") + "\n";
        var approved = Path.Combine(SnapshotFolder, name + ".json");
        if (Environment.GetEnvironmentVariable("UPDATE_CLI_JSON_SNAPSHOTS") == "1")
        {
            Directory.CreateDirectory(SnapshotFolder);
            File.WriteAllText(approved, actual);
            return;
        }

        await Assert.That(File.Exists(approved)).IsTrue().Because($"No approved snapshot for '{name}'.");
        await Assert.That(actual).IsEqualTo(File.ReadAllText(approved).ReplaceLineEndings("\n"));
    }

    [Test]
    public async Task Every_run_command_has_a_snapshot_case()
    {
        var run = GraphCommandLine.Create(new RecordingConsole(), new FakeProcessRunner(), new RecordingBrowser())
            .Subcommands.Single(command => command.Name == "run");
        var covered = Cases.Select(row => row.Item2.Split(' ')[1]).ToHashSet(StringComparer.Ordinal);

        foreach (var command in run.Subcommands)
        {
            await Assert.That(covered).Contains(command.Name);
        }
    }

    internal static string SnapshotFolder { get; } =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Tooling", "JsonSnapshots"));

    internal static string SampleFolder { get; } = Path.Combine(Site.LlmsTxtTests.FindDocs(), "graph-theory", "dot");

    /// <summary>The folder of the documentation's sample cost matrices.</summary>
    internal static string DataFolder { get; } = Path.Combine(Site.LlmsTxtTests.FindDocs(), "data");

    /// <summary>Splits a command line into words, replacing each sample file name (a graph or a cost matrix) with its full path.</summary>
    internal static string[] Arguments(string commandLine, TempDirectory temp)
    {
        var graphMl = temp.WriteFile("sample.graphml", GraphMl);
        var tree = temp.WriteFile("tree.dot", Tree);
        var firstPath = temp.WriteFile("first-path.dot", FirstPath);
        var secondPath = temp.WriteFile("second-path.dot", SecondPath);
        var negativeCycle = temp.WriteFile("negative-cycle.dot", NegativeCycle);
        return
        [
            .. commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => word switch
            {
                "sample.graphml" => graphMl,
                "tree.dot" => tree,
                "first-path.dot" => firstPath,
                "second-path.dot" => secondPath,
                "negative-cycle.dot" => negativeCycle,
                _ when word.EndsWith(".dot", StringComparison.Ordinal) => Path.Combine(SampleFolder, word),
                _ when word.EndsWith(".csv", StringComparison.Ordinal) => Path.Combine(DataFolder, word),
                _ => word,
            }),
        ];
    }
}
