# How Graphs Work

This page describes the graph types of Net.Code.Graph and the rules they follow: what a vertex and an edge can be, when two vertices are the same, how weights reach the algorithms, what changing a graph costs, how to bring your own graph type, and what is safe to do from several threads.

## Packages and namespaces

| Package | Namespace | Contains |
|---|---|---|
| `Net.Code.Graph` | `Net.Code.Graph` | Graph types and interfaces, every algorithm as an extension method, implicit search (`Search`). |
| | `Net.Code.Graph.Algorithms.*` | The result types of the algorithms. |
| | `Net.Code.Graph.Serialization.GraphMl` | GraphML reading and writing. |
| `Net.Code.Graph.Visualization` | `Net.Code.Graph.Visualization` | The interactive HTML graph view. |
| `Net.Code.Graph.Graphviz` | `Net.Code.Graph.Graphviz` | Writing Graphviz DOT. |

`using Net.Code.Graph;` is enough to build a graph and run any algorithm. Result types live in `Algorithms.*`, but code rarely names them, because `var` holds them.

## Graph types

There are two graph types: `DirectedAdjacencyGraph<TVertex, TEdge>` for directed graphs and `UndirectedGraph<TVertex, TEdge>` for undirected ones. Both allow self-loops and parallel edges. The `Graph` class creates them: `Graph.CreateDirected` and `Graph.CreateUndirected` take a collection of edges and optionally an `IEqualityComparer<TVertex>`, and `Graph.FromEdges` builds a directed graph from edges listed as arguments. Edges given as tuples become `Edge<TVertex>` values; edges of your own type keep that type.

```csharp
using Net.Code.Graph;

var routes = Graph.CreateDirected<string, Route>(
[
    new("Brussels", "Amsterdam", 173),
    new("Amsterdam", "Copenhagen", 622),
]);

routes.AddEdge(new Route("brussels", "Paris", 264));
Console.WriteLine(routes.VertexCount); // 5

var caseInsensitive = Graph.CreateDirected<string, Route>(
    [new("Brussels", "Amsterdam", 173), new("brussels", "Paris", 264)],
    StringComparer.OrdinalIgnoreCase);
Console.WriteLine(caseInsensitive.VertexCount); // 3

record Route(string Source, string Target, int Km) : IEdge<string>;
```

Algorithms are extension methods on four interfaces: `IReadOnlyDirectedGraph<TVertex, TEdge>` and `IReadOnlyUndirectedGraph<TVertex, TEdge>`, and their mutable forms `IMutableDirectedGraph` and `IMutableUndirectedGraph`, which add `AddVertex`, `AddEdge`, `RemoveVertex` and `RemoveEdge`. The concrete graphs also offer `AddVertices`, `AddEdges`, `RemoveVertexWhere` and `RemoveEdgeWhere`. Directed graphs list incoming edges with `InEdges` as well as outgoing ones with `OutEdges`.

## Vertices and edges

A vertex can be any non-null type: a string, a number, a record, a struct or a class. An edge is any type that implements `IEdge<TVertex>`, which has only `Source` and `Target`; records and record structs work well.

Two vertices are the same vertex when the graph's comparer says so. The comparer is chosen when the graph is created, is exposed as `VertexComparer`, and is used by every algorithm; algorithms take no comparer of their own. Without one, the graph uses the type's default equality, so a class without value equality is compared by reference.

## Weights

Weights are not part of the graph. An algorithm that needs them takes a selector, such as `route => route.Km`, and reads the weight from the edge when it needs it. The same graph can therefore be searched by distance, by time or by cost.

The type the selector returns decides the type of the answer. Shortest paths and spanning trees accept any numeric type that implements `INumber<T>`, such as `int`, `long`, `double` or `decimal`, and compute in it with checked arithmetic, so an overflow throws instead of giving a wrong answer. Maximum flow and the distance measurements (eccentricity, radius, diameter) take `double`. PageRank, centrality, coloring, matching and the structure algorithms do not use weights.

## Changing a graph

Adding a vertex or an edge takes amortized constant time. Removing a vertex removes its edges too. Removal marks the vertex or edge as removed in place, and the next read, such as listing vertices or edges or running an algorithm, compacts the graph once, in `O(|V| + |E|)`; removing many items and then reading costs one compaction, not one per item.

The first algorithm call after a change builds a compact, read-only snapshot of the adjacency, in `O(|V| + |E|)`, and later calls reuse it until the graph changes again. Results never depend on the graph after they are returned: a path, an order or a set of components obtained before a change stays valid, and keeps describing the graph as it was.

## Your own graph type

Every algorithm works on any implementation of `IReadOnlyDirectedGraph<TVertex, TEdge>` or `IReadOnlyUndirectedGraph<TVertex, TEdge>`. The library reads it through `Vertices`, `OutEdges` (directed) or `Edges` (undirected), and `VertexComparer`, so that member must be correct, and builds the same snapshot as for its own graphs, but it cannot know when your graph changes, so it builds the snapshot again for every algorithm call. For repeated queries on a large graph, copy it once into a `DirectedAdjacencyGraph` or `UndirectedGraph`. If your directed graph can list incoming edges directly, implement `InEdges`: the default implementation scans every edge.

When the graph is too large to build, or is defined by a rule, such as the moves of a puzzle or the cells of a grid, use [implicit search](IMPLICIT_SEARCH.md), which takes a function that lists the neighbours of a node.

## Threads

Reading is safe from several threads at once: listing vertices and edges and running algorithms, including the first call that builds or compacts the snapshot. Changing a graph is not: a change must not overlap with any other read or change of the same graph. Results are immutable and can be shared freely.

## See also

- [Complexity](COMPLEXITY.md) gives the cost of every operation.
- [Performance](PERFORMANCE.md) measures the design against QuikGraph.
- [Graph theory: modeling a graph](graph-theory/02-modeling-graphs-in-net-code-graph.md) explains the choices behind vertex and edge types.
