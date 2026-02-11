# Graph Representations

Graph-theory courses usually introduce two baseline internal representations:

adjacency lists and adjacency matrices.

`Net.Code.Graph` uses adjacency-list style structures (`DirectedAdjacencyGraph` and `UndirectedGraph`) because they scale well for sparse graphs.

## Why It Matters

Adjacency-list space is typically proportional to vertices plus edges, while adjacency-matrix space is proportional to the square of the vertex count. Matrices make direct edge-existence checks constant-time by index lookup, but adjacency lists make neighbor traversal much more natural for breadth-first search (BFS), depth-first search (DFS), and shortest-path algorithms.

## Quick Complexity Comparison

| Operation | Adjacency List | Adjacency Matrix |
|---|---|---|
| Space | `O(|V| + |E|)` | `O(|V|^2)` |
| Enumerate neighbors of `v` | `O(deg(v))` | `O(|V|)` |
| Check edge `(u, v)` | `O(deg(u))` worst-case | `O(1)` |

Practical takeaway: sparse graphs usually prefer adjacency lists, while very dense graphs or workloads dominated by edge-existence checks may benefit from matrix-style representations.

## Convert a Graph to Adjacency List and Matrix Views

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<string>("A", "B"),
    new Edge<string>("A", "C"),
    new Edge<string>("B", "D"),
    new Edge<string>("C", "D"));

// Adjacency list view.
var adjacency = graph.Vertices.ToDictionary(
    v => v,
    v => graph.OutEdges(v).Select(e => e.Target).ToArray(),
    StringComparer.Ordinal);

// Adjacency matrix view (0/1 reachability by one edge).
var vertices = graph.Vertices.OrderBy(v => v, StringComparer.Ordinal).ToArray();
var indexByVertex = vertices
    .Select((vertex, index) => (vertex, index))
    .ToDictionary(pair => pair.vertex, pair => pair.index, StringComparer.Ordinal);
var matrix = new int[vertices.Length, vertices.Length];

foreach (var edge in graph.Edges)
{
    matrix[indexByVertex[edge.Source], indexByVertex[edge.Target]] = 1;
}
```

## CLI as Representation Interop

The CLI can parse GraphML, DOT, and GML as external representations:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- convert --input docs/graph-theory/dot/dependency-dag.dot --to dot --output docs/graph-theory/dot/dependency-dag.normalized.dot
```

Then render a visual representation for review:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- render --input docs/graph-theory/dot/dependency-dag.dot --format svg --output docs/graph-theory/dot/dependency-dag.svg
```

## Practice

1. Use `inspect` on `types-complete-k4.dot`.
2. Estimate adjacency matrix density from `vertexCount` and `edgeCount`.
3. Compare with `dependency-dag.dot` and explain which is sparser.

Previous: [Types of Graphs](06-types-of-graphs.md)  
Next: [Walks, Paths, and Cycles](08-walks-paths-and-cycles.md)
