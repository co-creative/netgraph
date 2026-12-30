<!-- Generated from docs/GRAPH_MODEL.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# How graphs work

This page describes the graph types of Net.Code.Graph and the rules they follow: what a vertex and an edge can be, when two vertices are the same, how weights reach the algorithms, what changing a graph costs, how to look at part of a graph through a view, how to bring your own graph type, and what is safe to do from several threads.

## Packages and namespaces

| Package | Namespace | Contains |
|---|---|---|
| `Net.Code.Graph` | `Net.Code.Graph` | Graph types and interfaces, every algorithm as an extension method, implicit search (`Search`). |
| | `Net.Code.Graph.Algorithms.*` | The result types of the algorithms. |
| | `Net.Code.Graph.Serialization` | Reading and writing GraphML, DOT, GML and JSON Graph Format files and edge lists (`GraphReader`, `GraphWriter`), with the serializers per format in `.GraphMl`, `.Dot` and `.Gml`. |
| `Net.Code.Graph.Visualization` | `Net.Code.Graph.Visualization` | The interactive HTML graph view. |
| `Net.Code.Graph.Msagl` | `Net.Code.Graph.Msagl` | [Layouts computed by Microsoft Automatic Graph Layout (MSAGL)](https://co-creative.github.io/netgraph/MSAGL.md): vertex positions, edge routes and Scalable Vector Graphics (SVG). |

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

Weights are not stored in the graph. An algorithm that needs them takes a selector, such as `route => route.Km`, and reads each weight from its edge, so one graph can be searched by distance with one selector and by time with another.

The type the selector returns decides the type of the answer. Shortest paths and spanning trees accept any numeric type that implements `INumber<T>`, such as `int`, `long`, `double` or `decimal`, and compute in it with checked arithmetic, so an overflow throws instead of giving a wrong answer. Maximum flow and the distance measurements (eccentricity, radius, diameter) take `double`. PageRank, centrality, coloring, matching and the structure algorithms do not use weights.

## Changing a graph

Adding a vertex or an edge takes amortized constant time. Removing a vertex removes its edges too. Removal marks the vertex or edge as removed in place, and the next read, such as listing vertices or edges or running an algorithm, compacts the graph once, in `O(|V| + |E|)`; removing many items and then reading costs one compaction, not one per item.

The first algorithm call after a change builds a compact, read-only snapshot of the adjacency, in `O(|V| + |E|)`, and later calls reuse it until the graph changes again. Results never depend on the graph after they are returned: a path, an order or a set of components obtained before a change stays valid, and keeps describing the graph as it was.

## Views

A view lets an algorithm run on a different reading of a graph without building a new one. `Reversed()` turns every edge of a directed graph around, so a search from a vertex finds what leads to it instead of what it leads to. `AsUndirected()` reads a directed graph as undirected, so the algorithms for undirected graphs, such as bridges and articulation points, apply to it. `Subgraph(vertexPredicate, edgePredicate)` keeps the vertices and edges that match, and `Subgraph(vertices)` keeps a set of vertices and the edges between them.

```csharp
using Net.Code.Graph;

var roads = Graph.CreateUndirected<string, Road>(
[
    new("Antwerp", "Brussels", 45, Open: true),
    new("Brussels", "Liège", 97, Open: false),
    new("Antwerp", "Hasselt", 80, Open: true),
    new("Hasselt", "Liège", 42, Open: true),
]);

var open = roads.Subgraph(edgePredicate: road => road.Open);
Console.WriteLine(open.ShortestPath("Brussels", "Liège", road => road.Km)); // Brussels -> Antwerp -> Hasselt -> Liège (cost 167)

var builds = Graph.CreateDirected<string>([("app", "lib"), ("lib", "core"), ("tool", "core")]);
Console.WriteLine(string.Join(", ", builds.Reversed().BreadthFirst("core"))); // core, lib, tool, app

record Road(string Source, string Target, int Km, bool Open) : IEdge<string>;
```

A view copies neither the vertices nor the edges, and it follows the graph: after a change to the graph, the next call on the view sees the change. `Reversed()` and `AsUndirected()` reuse the adjacency snapshot of the graph. A subgraph builds its own snapshot of what it keeps, in `O(|V| + |E|)`, the first time it is used after the graph changes, so its predicates should depend only on the vertex or edge they are given. The edges of a reversed view are `ReversedEdge<TVertex, TEdge>` values, whose `Source` is the vertex the edge leaves in the view; `Original` gives the edge of the graph, for example to read its weight with `e => e.Original.Km`. Views are read-only and can be combined, as in `graph.Reversed().Subgraph(vertexPredicate: v => v != "core")`.

## Your own graph type

Every algorithm works on any implementation of `IReadOnlyDirectedGraph<TVertex, TEdge>` or `IReadOnlyUndirectedGraph<TVertex, TEdge>`. The library reads it through `Vertices`, `OutEdges` (directed) or `Edges` (undirected), and `VertexComparer`, so that member must be correct, and builds the same snapshot as for its own graphs, but it cannot know when your graph changes, so it builds the snapshot again for every algorithm call. For repeated queries on a large graph, copy it once into a `DirectedAdjacencyGraph` or `UndirectedGraph`. If your directed graph can list incoming edges directly, implement `InEdges`: the default implementation scans every edge.

When the graph is too large to build, or is defined by a rule, such as the moves of a puzzle or the cells of a grid, use [implicit search](IMPLICIT_SEARCH.md), which takes a function that lists the neighbors of a node.

## Threads

Reading is safe from several threads at once: listing vertices and edges and running algorithms, including the first call that builds or compacts the snapshot. Changing a graph is not: a change must not overlap with any other read or change of the same graph. Results are immutable and can be shared freely.

## See also

- [Complexity](https://co-creative.github.io/netgraph/COMPLEXITY.md) gives the cost of every operation.
- [Performance](https://co-creative.github.io/netgraph/PERFORMANCE.md) measures the design against QuikGraph.
- [Graph theory: modeling a graph](https://co-creative.github.io/netgraph/graph-theory/modeling-a-graph.md) explains the choices behind vertex and edge types.
