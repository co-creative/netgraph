# Shortest Paths

Shortest-path algorithms minimize total path cost.

Use [`route-map.dot`](dot/route-map.dot), where each edge has `weight=<number>`.

## Core Theory

Path cost is the sum of edge weights along a route. Single-source shortest path (SSSP) computes distances from one source to all reachable vertices, and point-to-point shortest path is typically derived from that result by extracting a target path.

## Algorithm Selection and Guarantees

### Dijkstra

Dijkstra requires non-negative edge weights. Its greedy invariant is that once a vertex is removed from the priority queue with minimal tentative distance, that distance is final. A typical binary-heap implementation runs in `O((|V| + |E|) log |V|)`.

### Bellman-Ford

Bellman-Ford supports negative weights by repeatedly relaxing all edges for `|V| - 1` rounds. One extra round detects reachable negative cycles. Typical complexity is `O(|V| * |E|)`.

### A*

A* uses `f(n) = g(n) + h(n)`, where `g(n)` is known cost from source to `n` and `h(n)` is an estimated remaining cost to the goal. If `h` is admissible (never overestimates), A* remains optimal. With `h = 0`, A* behaves like Dijkstra.

## In Library Code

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

var dijkstra = graph.Algorithms().ShortestPath().Dijkstra("A", edge => edge.Weight);
var hasPath = dijkstra.TryGetPath("F", out var path);
var distance = dijkstra.GetDistance("F");
```

In this library, Dijkstra and A* reject negative edge weights, while Bellman-Ford reports negative-cycle information through result metadata.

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

Use Dijkstra when all weights are non-negative, Bellman-Ford when negative weights may appear, and A-star (A*) when you have a high-quality admissible heuristic. If the graph is acyclic, directed acyclic graph (DAG) shortest paths are typically the best choice because they allow linear-time relaxation over topological order.

## Practice

1. Increase `A -> C` weight in `route-map.dot` and re-run Dijkstra.
2. Add a cheaper alternate edge and compare the returned path.
3. Run `bellman-ford` in CLI and compare output shape with Dijkstra.

Previous: [Traversal and Reachability](03-traversal-and-reachability.md)  
Next: [CLI Practice Lab](05-cli-practice-lab.md)
