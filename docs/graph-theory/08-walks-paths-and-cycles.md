# Walks, Paths, and Cycles

These terms are close but different:

1. Walk: sequence of vertices/edges where repetition is allowed.
2. Trail: walk with no repeated edge.
3. Path: walk with no repeated vertex.
4. Cycle (directed): path that starts and ends at the same vertex.

## Theory Notes

1. Length of a walk/path is the number of edges, not vertices.
2. Every path is a trail, and every trail is a walk.
3. Not every walk is a trail/path because repetition may occur.
4. A DAG has no directed cycles, which is exactly why topological ordering exists.

Use this playground DOT graph:
[`dot/walks-and-cycles.dot`](dot/walks-and-cycles.dot)

## Code Example: Detect Cycle Presence in a Directed Graph

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<string>("A", "B"),
    new Edge<string>("B", "C"),
    new Edge<string>("C", "A"),
    new Edge<string>("C", "D"),
    new Edge<string>("D", "E"));

var topo = graph.Algorithms().Structure().TopologicalSort();
if (topo.HasCycle)
{
    Console.WriteLine("Graph contains at least one directed cycle.");
}
```

Cycle intuition:

1. Topological ordering requires at least one vertex with in-degree zero.
2. In a directed cycle, every vertex has a predecessor in the cycle.
3. So a pure cycle prevents full topological ordering.

## Code Example: Path Query via Shortest Path Result

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct WeightedEdge(string Source, string Target, double Weight) : IEdge<string>;

var graph = Graph.CreateDirected<string, WeightedEdge>(
[
    new("A", "B", 1),
    new("B", "C", 1),
    new("C", "A", 1),
    new("C", "D", 2),
    new("D", "E", 1)
]);

var result = graph.Algorithms().ShortestPath().Dijkstra("A", edge => edge.Weight);
var reachable = result.TryGetPath("E", out var path);
```

## CLI Illustration

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/walks-and-cycles.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/walks-and-cycles.dot --source A --target E --algorithm dijkstra --json
```

The CLI output gives a concrete path and distance, which helps distinguish "reachable path" from "cycle existence."

## Practice

1. Remove edge `C -> A` in `walks-and-cycles.dot`.
2. Re-run your topological-sort check in code.
3. Explain why cycle detection changed.

Previous: [Graph Representations](07-graph-representations.md)  
Next: [Graph Measurements and Connectivity](09-graph-measurements-and-connectivity.md)
