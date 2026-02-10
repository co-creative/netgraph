# Traversal and Reachability

Traversal answers: "What can I reach from this start vertex?"

1. BFS explores by layers (fewest edges first).
2. DFS explores depth-first (following one branch before backtracking).

## Practical Example (Dependency Graph)

Use [`dependency-dag.dot`](dot/dependency-dag.dot) as the conceptual picture, then run traversal in code:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<string>("WebApp", "Api"),
    new Edge<string>("WebApp", "Auth"),
    new Edge<string>("Api", "Domain"),
    new Edge<string>("Auth", "Domain"),
    new Edge<string>("Domain", "Persistence"));

var bfs = graph.Algorithms().Traversal().BreadthFirst("WebApp");
var dfs = graph.Algorithms().Traversal().DepthFirst("WebApp");

// bfs.VisitOrder: level-based discovery
// dfs.VisitOrder: depth-first discovery
```

## CLI Support in This Repository

Current CLI focus is structural inspection and shortest paths, not BFS/DFS execution.

Use it to validate your traversal input graph first:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot
```

Then run BFS/DFS in your application code for behavior-level testing.

## Practice

1. Add a new edge from `Auth` to `Persistence`.
2. Re-run BFS from `WebApp`.
3. Observe how earlier reachability to `Persistence` changes the visit order.

Previous: [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)  
Next: [Shortest Paths](04-shortest-paths.md)
