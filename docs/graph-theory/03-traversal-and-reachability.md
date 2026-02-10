# Traversal and Reachability

Traversal answers: "What can I reach from this start vertex?"

1. BFS explores by layers (fewest edges first).
2. DFS explores depth-first (following one branch before backtracking).

## Algorithm Intuition

### BFS

1. Use a queue.
2. Visit the start vertex first.
3. Repeatedly dequeue one vertex and enqueue unvisited neighbors.

Consequence:

1. Vertices are visited in non-decreasing number of hops from the start.
2. On unweighted graphs, BFS gives shortest paths by edge count.

### DFS

1. Use a stack (or recursion).
2. Follow one branch as far as possible.
3. Backtrack when no unvisited neighbor remains.

Consequence:

1. DFS is excellent for structural checks (cycle detection, connected components, articulation points, bridges).
2. Visit order is sensitive to neighbor ordering.

## Complexity

For adjacency-list graphs:

1. BFS time: `O(|V| + |E|)`.
2. DFS time: `O(|V| + |E|)`.
3. Extra space: `O(|V|)` for visited state + queue/stack.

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

Interpretation:

1. BFS helps answer "what becomes reachable first?"
2. DFS helps answer "what structure do I encounter along deep branches?"

## CLI Support in This Repository

Use the CLI to run traversal scenarios directly:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run traversal --input docs/graph-theory/dot/dependency-dag.dot --start WebApp --strategy bfs --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run traversal --input docs/graph-theory/dot/dependency-dag.dot --start WebApp --strategy dfs --json
```

For DAG reachability plus ordering checks:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run topological-sort --input docs/graph-theory/dot/dependency-dag.dot --json
```

## Practice

1. Add a new edge from `Auth` to `Persistence`.
2. Re-run BFS from `WebApp`.
3. Observe how earlier reachability to `Persistence` changes the visit order.

Previous: [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)  
Next: [Shortest Paths](04-shortest-paths.md)
