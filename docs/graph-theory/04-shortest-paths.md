# Shortest Paths

## Real-Life Question

What is the lowest-cost route from warehouse `A` to customer zone `F`, and how does that decision change when discounts or penalties introduce negative costs?

## Concept

Shortest-path algorithms minimize total path cost, where cost is the sum of edge weights on a route. Single-source shortest path computes distances from one source to all reachable vertices, and point-to-point routing is then extracted from that result.

Dijkstra is optimal for non-negative weights and runs in `O((|V| + |E|) log |V|)` with a binary heap. Bellman-Ford handles negative weights and detects negative cycles with `O(|V| * |E|)` complexity. A-star (A*) uses `f(n) = g(n) + h(n)` and remains optimal when the heuristic `h` is admissible; when `h = 0`, it degenerates to Dijkstra.

## Model It with `Net.Code.Graph`

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct WeightedEdge(string Source, string Target, double Weight) : IEdge<string>;

var graph = Graph.CreateDirected<string, WeightedEdge>(
[
    new("A", "B", 2),
    new("A", "C", 6),
    new("B", "C", 2),
    new("B", "D", 2),
    new("C", "D", 2),
    new("C", "E", 4),
    new("D", "E", 1),
    new("D", "F", 7),
    new("E", "F", 1)
]);
```

This mirrors [`route-map.dot`](dot/route-map.dot), where `weight` attributes represent route cost.

## Solve the Question

Use Dijkstra for the baseline route:

```csharp
var dijkstra = graph.Algorithms().ShortestPath().Dijkstra("A", edge => edge.Weight);
var hasPath = dijkstra.TryGetPath("F", out var path);
var distance = dijkstra.GetDistance("F");
```

Use CLI to compare Dijkstra, A*, and Bellman-Ford quickly:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm astar --heuristic-key h --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm bellman-ford --json
```

In this library, Dijkstra and A* reject negative weights, while Bellman-Ford reports negative-cycle metadata.

## Practice

1. Increase `A -> C` weight in `route-map.dot` and re-run Dijkstra.
2. Add a cheaper alternate edge and compare the returned path.
3. Run Bellman-Ford and compare output shape with Dijkstra.

Previous: [Traversal and Reachability](03-traversal-and-reachability.md)  
Next: [CLI Practice Lab](05-cli-practice-lab.md)
