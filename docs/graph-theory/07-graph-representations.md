# Graph Representations

As the network grows to millions of links, which representation keeps planning jobs within memory limits and overnight processing windows?

## Concept

Representation is a performance decision with algorithm consequences. Adjacency lists store only existing edges and usually require `O(|V| + |E|)` space, which is ideal for sparse graphs. Adjacency matrices allocate `O(|V|^2)` space but allow direct `O(1)` edge lookup by index, which can help dense graphs or edge-existence-heavy workloads.

`Net.Code.Graph` uses adjacency-list style structures (`DirectedAdjacencyGraph` and `UndirectedGraph`) because most production graphs are sparse and most core algorithms repeatedly enumerate neighbors.

| Operation | Adjacency List | Adjacency Matrix |
|---|---|---|
| Space | `O(|V| + |E|)` | `O(|V|^2)` |
| Enumerate neighbors of `v` | `O(deg(v))` | `O(|V|)` |
| Check edge `(u, v)` | `O(deg(u))` worst-case | `O(1)` |

## Model It with `Net.Code.Graph`

```csharp
using System;
using System.Linq;
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>(
[
    new("A", "B"),
    new("A", "C"),
    new("B", "D"),
    new("C", "D")
]);

var adjacency = graph.Vertices.ToDictionary(
    v => v,
    v => graph.OutEdges(v).Select(e => e.Target).ToArray(),
    StringComparer.Ordinal);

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

## Solve the Question

Use CLI to inspect candidate graphs and estimate sparsity before selecting internal strategy.

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/types-complete-k4.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- convert --input docs/graph-theory/dot/dependency-dag.dot --to dot --output docs/graph-theory/dot/dependency-dag.normalized.dot
```

If density is low, adjacency-list structures are typically the right default. If density is high and direct edge existence dominates, matrix-style views may be justified for specific workloads.

## Practice

1. Compare `types-complete-k4.dot` with `dependency-dag.dot` using `inspect`.
2. Estimate matrix fill ratio for both.
3. Explain which representation you would prioritize and why.

Previous: [Types of Graphs](06-types-of-graphs.md)  
Next: [Walks, Paths, and Cycles](08-walks-paths-and-cycles.md)

