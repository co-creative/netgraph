# Shortest Paths

Shortest-path algorithms minimize total path cost.

Use [`route-map.dot`](dot/route-map.dot), where each edge has `weight=<number>`.

## In Library Code

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct WeightedEdge(string Source, string Target, double Weight) : IEdge<string>;

var graph = Graph.CreateDirected<string, WeightedEdge>()
{
    new("A", "B", 2),
    new("A", "C", 6),
    new("B", "C", 2),
    new("B", "D", 2),
    new("C", "D", 2),
    new("C", "E", 4),
    new("D", "E", 1),
    new("D", "F", 7),
    new("E", "F", 1)
};

var dijkstra = graph.Algorithms().ShortestPath().Dijkstra("A", edge => edge.Weight);
var hasPath = dijkstra.TryGetPath("F", out var path);
var distance = dijkstra.GetDistance("F");
```

## In the CLI

Run Dijkstra directly on DOT input:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm dijkstra --json
```

Run A* with vertex heuristic key `h` (defined on DOT nodes):

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm astar --heuristic-key h --json
```

## Choosing an Algorithm

1. Use Dijkstra when all edge weights are non-negative.
2. Use Bellman-Ford when negative weights can appear.
3. Use A* when you have a good admissible heuristic.

## Practice

1. Increase `A -> C` weight in `route-map.dot` and re-run Dijkstra.
2. Add a cheaper alternate edge and compare the returned path.
3. Run `bellman-ford` in CLI and compare output shape with Dijkstra.

Previous: [Traversal and Reachability](03-traversal-and-reachability.md)  
Next: [CLI Practice Lab](05-cli-practice-lab.md)
