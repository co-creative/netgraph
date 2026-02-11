# Traversal and Reachability

## Real-Life Question

If a core service fails, which downstream services are affected first, and which are only discovered after deeper dependency traversal?

## Concept

Traversal answers reachability questions from a chosen start vertex. Breadth-first search (BFS) explores by layers and therefore reveals vertices in non-decreasing hop count. Depth-first search (DFS) follows one branch as far as possible before backtracking, which makes it useful for structural reasoning such as cycle detection, component discovery, articulation points, and bridges.

For adjacency-list graphs, both algorithms run in `O(|V| + |E|)` time with `O(|V|)` extra space for visited state and traversal frontier. The difference is not asymptotic complexity but traversal order and the kind of insight that order gives.

## Model It with `Net.Code.Graph`

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>(
[
    new("WebApp", "Api"),
    new("WebApp", "Auth"),
    new("Api", "Domain"),
    new("Auth", "Domain"),
    new("Domain", "Persistence")
]);
```

This model matches the directed dependency semantics in [`dependency-dag.dot`](dot/dependency-dag.dot).

## Solve the Question

Run both traversals from the failing root service and compare visit order.

```csharp
var bfs = graph.Algorithms().Traversal().BreadthFirst("WebApp");
var dfs = graph.Algorithms().Traversal().DepthFirst("WebApp");
```

Use CLI to reproduce the same analysis quickly:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run traversal --input docs/graph-theory/dot/dependency-dag.dot --start WebApp --strategy bfs --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run traversal --input docs/graph-theory/dot/dependency-dag.dot --start WebApp --strategy dfs --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run topological-sort --input docs/graph-theory/dot/dependency-dag.dot --json
```

In practice, BFS highlights immediate blast radius first, while DFS reveals deep dependency chains and structural shape.

## Practice

1. Add a new edge from `Auth` to `Persistence`.
2. Re-run BFS from `WebApp`.
3. Observe how earlier reachability to `Persistence` changes the visit order.

Previous: [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)  
Next: [Shortest Paths](04-shortest-paths.md)
