
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        public int RunCliques(Invocation invocation, string input, bool maximum, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var undirected = AsUndirectedGraph(graph);
                IReadOnlyList<IReadOnlyList<string>> cliques = maximum
                    ? [[.. undirected.MaximumClique(cancellationToken)]]
                    : [.. undirected.MaximalCliques(cancellationToken)
                        .Select(clique => (IReadOnlyList<string>)[.. clique.Order(StringComparer.Ordinal)])
                        .OrderByDescending(clique => clique.Count)
                        .ThenBy(clique => string.Join("\n", clique), StringComparer.Ordinal)];
                if (maximum && cliques[0].Count == 0)
                {
                    cliques = [];
                }

                var result = new CliquesPayload { InputDirected = graph.IsDirected, Maximum = maximum, Cliques = cliques };
                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"cliqueCount: {result.Cliques.Count}");
                _console.WriteLine($"largest: {(result.Cliques.Count == 0 ? 0 : result.Cliques[0].Count)}");
                for (var i = 0; i < result.Cliques.Count; i++)
                {
                    _console.WriteLine($"clique[{i}]: {string.Join(", ", result.Cliques[i])}");
                }

                return ExitCodes.Success;
            });

        public int RunVertexCover(Invocation invocation, string input) =>
            ExecuteCommon(invocation, () =>
            {
                var graph = LoadGraph(invocation, input);
                var cover = AsUndirectedGraph(graph).ApproximateMinimumVertexCover();
                var result = new VertexCoverPayload { InputDirected = graph.IsDirected, Vertices = [.. cover] };
                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"inputDirected: {result.InputDirected.ToString().ToLowerInvariant()}");
                _console.WriteLine($"size: {result.Vertices.Count}");
                _console.WriteLine($"vertices: {string.Join(", ", result.Vertices)}");
                return ExitCodes.Success;
            });
    }
}
