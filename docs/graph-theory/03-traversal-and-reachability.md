# Traversal and Reachability

Traversal answers: "What can I reach from this start vertex?"

Breadth-first search (BFS) explores by layers (fewest edges first), while depth-first search (DFS) explores depth-first by following one branch before backtracking.

## Algorithm Intuition

### Breadth-First Search (BFS)

The BFS process is queue-driven: visit the start vertex, repeatedly dequeue one vertex, and enqueue unvisited neighbors.

As a consequence, vertices are visited in non-decreasing number of hops from the start. On unweighted graphs, this gives shortest paths measured by edge count.

### Depth-First Search (DFS)

DFS is stack- (or recursion-) driven: follow one branch as far as possible, then backtrack when no unvisited neighbor remains.

This makes DFS a strong foundation for structural checks such as cycle detection, connected components, articulation points, and bridges. Visit order remains sensitive to neighbor ordering.

## Complexity

For adjacency-list graphs, BFS and DFS both run in `O(|V| + |E|)` time and use `O(|V|)` extra space for visited state plus queue/stack.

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

Interpretation is practical: BFS helps answer “what becomes reachable first?”, while DFS helps answer “what structure do I encounter along deep branches?”.

## CLI Support in This Repository

Use the command-line interface (CLI) to run traversal scenarios directly:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run traversal --input docs/graph-theory/dot/dependency-dag.dot --start WebApp --strategy bfs --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run traversal --input docs/graph-theory/dot/dependency-dag.dot --start WebApp --strategy dfs --json
```

For directed acyclic graph (DAG) reachability plus ordering checks:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run topological-sort --input docs/graph-theory/dot/dependency-dag.dot --json
```

## Practice

1. Add a new edge from `Auth` to `Persistence`.
2. Re-run BFS from `WebApp`.
3. Observe how earlier reachability to `Persistence` changes the visit order.

Previous: [Modeling Graphs in .NET](02-modeling-graphs-in-net-code-graph.md)  
Next: [Shortest Paths](04-shortest-paths.md)
