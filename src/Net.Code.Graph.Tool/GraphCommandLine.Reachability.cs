using System.CommandLine;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCommandLine
{
    private static IEnumerable<Command> Reachability(GraphCli.CommandRuntime runtime) =>
    [
        InputCommand(
            "condensation",
            "Condense every strongly connected component into one vertex and list the edges between components.",
            runtime.RunCondensation),
        InputCommand(
            "transitive-closure",
            "List an edge for every pair of vertices joined by a path, marking the edges the graph does not have.",
            runtime.RunTransitiveClosure),
        InputCommand(
            "transitive-reduction",
            "Keep the fewest edges of a directed acyclic graph that preserve reachability, and list the edges left out.",
            runtime.RunTransitiveReduction),
        InputCommand(
            "eulerian",
            "Find a walk that uses every edge exactly once, along the arrows on a directed graph.",
            runtime.RunEulerian),
    ];
}
