# Walks, Paths, and Cycles

## Real-Life Question

Why does a deployment workflow keep looping or stalling, and how can you prove whether the issue is a true dependency cycle or just a longer valid route?

## Concept

A walk allows repeated vertices and edges, a trail disallows repeated edges, and a path disallows repeated vertices. A directed cycle is a path that starts and ends at the same vertex. These distinctions matter because cycle-sensitive algorithms, such as topological sorting, are only valid when directed cycles are absent.

Length is measured in edges, not vertices. Every path is a trail and every trail is a walk, but not the reverse. In a directed acyclic graph, topological ordering exists because at least one vertex always has in-degree zero during elimination.

Use [`dot/walks-and-cycles.dot`](dot/walks-and-cycles.dot) as the working example.

## Model It with `Net.Code.Graph`

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>(
[
    new("A", "B"),
    new("B", "C"),
    new("C", "A"),
    new("C", "D"),
    new("D", "E")
]);
```

## Solve the Question

First, test for cycle-sensitive scheduling feasibility:

```csharp
var topo = graph.Algorithms().Structure().TopologicalSort();
if (topo.HasCycle)
{
    Console.WriteLine("Graph contains at least one directed cycle.");
}
```

Then test whether a specific route is still reachable:

```csharp
using Net.Code.Graph.Abstractions;

readonly record struct WeightedEdge(string Source, string Target, double Weight) : IEdge<string>;

var weighted = Graph.CreateDirected<string, WeightedEdge>(
[
    new("A", "B", 1),
    new("B", "C", 1),
    new("C", "A", 1),
    new("C", "D", 2),
    new("D", "E", 1)
]);

var result = weighted.Algorithms().ShortestPath().Dijkstra("A", edge => edge.Weight);
var reachable = result.TryGetPath("E", out var path);
```

CLI equivalent:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/walks-and-cycles.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/walks-and-cycles.dot --source A --target E --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run topological-sort --input docs/graph-theory/dot/walks-and-cycles.dot --json
```

## Practice

1. Remove edge `C -> A` in `walks-and-cycles.dot`.
2. Re-run topological-sort and shortest-path checks.
3. Explain what changed in cycle feasibility versus reachability.

Previous: [Graph Representations](07-graph-representations.md)  
Next: [Graph Measurements and Connectivity](09-graph-measurements-and-connectivity.md)
