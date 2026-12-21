# Representations

A graph in memory is either a list of neighbors for every vertex or a table with a cell for every pair of vertices. The choice decides how much memory the graph takes and which questions are fast to answer, and for a graph with millions of edges it decides whether the graph fits in memory at all.

## Adjacency lists and matrices

Two representations cover almost every need. An adjacency list stores, for every vertex, the list of edges that leave it. It takes space in proportion to `|V| + |E|`, so it only pays for edges that exist, and it lists the neighbors of a vertex in time proportional to their number, its degree. An adjacency matrix is a `|V| × |V|` table with a mark in row `u`, column `v` when the edge `u -> v` exists. It answers "is there an edge from `u` to `v`?" in constant time, but it always takes `|V|²` cells, whether the graph has a hundred edges or a hundred million.

| Operation | Adjacency list | Adjacency matrix |
|---|---|---|
| Memory | `O(|V| + |E|)` | `O(|V|²)` |
| List the neighbors of `v` | `O(deg(v))` | `O(|V|)` |
| Check for the edge `(u, v)` | `O(deg(u))` | `O(1)` |

The density of a graph, its number of edges divided by the most it could have, decides between them. Most real graphs are sparse: a road network with a million junctions has a few million roads, not a trillion. Most graph algorithms also spend their time listing neighbors. Both facts favor adjacency lists, and Net.Code.Graph uses them: `DirectedAdjacencyGraph` and `UndirectedGraph` store each vertex's edges in arrays indexed by an internal vertex number, which keeps traversals fast and memory predictable. [How graphs work](../GRAPH_MODEL.md) and [Performance](../PERFORMANCE.md) describe the layout and its measured cost.

## Building a matrix

When a workload needs a matrix, for example to hand the graph to a numerical library, build one from the graph. Use the graph's own `VertexComparer` for anything keyed by vertex, so the matrix treats two vertices as equal exactly when the graph does:

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>([("A", "B"), ("A", "C"), ("B", "D"), ("C", "D")]);

var adjacency = graph.Vertices.ToDictionary(
    v => v,
    v => graph.OutEdges(v).Select(e => e.Target).ToArray(),
    graph.VertexComparer);

var vertices = graph.Vertices.OrderBy(v => v, StringComparer.Ordinal).ToArray();
var indexByVertex = vertices
    .Select((vertex, index) => (vertex, index))
    .ToDictionary(pair => pair.vertex, pair => pair.index, graph.VertexComparer);
var matrix = new int[vertices.Length, vertices.Length];

foreach (var edge in graph.Edges)
{
    matrix[indexByVertex[edge.Source], indexByVertex[edge.Target]] = 1;
}

var density = (double)graph.EdgeCount / (graph.VertexCount * (graph.VertexCount - 1));
Console.WriteLine(string.Join(", ", adjacency["A"])); // B, C
Console.WriteLine(density.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); // 0.33
```

The `StringComparer.Ordinal` passed to `OrderBy` only fixes the order of the matrix rows and columns.

## Measuring density

Measure the density of your largest graphs before choosing a representation. Below a few percent, which is nearly every real network, keep adjacency lists. A matrix only pays off for small, dense graphs or workloads dominated by edge lookups. The `graph` tool reports the counts you need:

```bash
graph inspect --input types-complete-k4.dot
graph inspect --input dependency-dag.dot
```

The complete graph [types-complete-k4.dot](dot/types-complete-k4.dot) has 4 vertices and 6 edges, the most an undirected graph on 4 vertices can have: a density of 1. The dependency graph [dependency-dag.dot](dot/dependency-dag.dot) has 5 vertices and 5 edges out of a possible 20, a density of 0.25.

## Try it

Paste a graph of your own into the [playground](https://co-creative.github.io/netgraph/playground/) and compute its density from the counts in the status line: `edges / (vertices × (vertices − 1))` for a directed graph, twice that for an undirected one. Compare it with the [city routes](https://co-creative.github.io/netgraph/playground/?sample=city-routes): 26 connections between 18 cities, a density of about 0.17, and real rail networks are far sparser still.
