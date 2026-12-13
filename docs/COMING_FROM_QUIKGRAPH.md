# Coming from QuikGraph

Net.Code.Graph covers the algorithms most QuikGraph code uses, with a smaller API: graphs are built from a collection of edges, every algorithm is an extension method that returns a result object, and shortest paths and spanning trees take weights of any numeric type. It is not a drop-in replacement. The names differ, there are no algorithm objects with events, and some QuikGraph features have no counterpart yet. This page maps one to the other.

## The same task in both

QuikGraph builds the graph by hand and returns a delegate that looks up a path:

```csharp fragment
using QuikGraph;
using QuikGraph.Algorithms;

var graph = new AdjacencyGraph<string, TaggedEdge<string, double>>();
graph.AddVerticesAndEdgeRange([
    new TaggedEdge<string, double>("A", "B", 2),
    new TaggedEdge<string, double>("B", "C", 3),
    new TaggedEdge<string, double>("A", "C", 6),
]);

TryFunc<string, IEnumerable<TaggedEdge<string, double>>> paths = graph.ShortestPathsDijkstra(edge => edge.Tag, "A");
if (paths("C", out var path))
{
    Console.WriteLine(path.Sum(edge => edge.Tag)); // 5
}
```

Net.Code.Graph takes the edges in the factory and returns a result:

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string, Road>([new("A", "B", 2), new("B", "C", 3), new("A", "C", 6)]);

var path = graph.ShortestPath("A", "C", road => road.Km);
Console.WriteLine(path); // A -> B -> C (cost 5)

record Road(string Source, string Target, double Km) : IEdge<string>;
```

## Graphs and edges

| QuikGraph | Net.Code.Graph |
|---|---|
| `new AdjacencyGraph<TVertex, TEdge>()` and `AddVerticesAndEdgeRange(edges)` | `Graph.CreateDirected<TVertex, TEdge>(edges)`, which returns a `DirectedAdjacencyGraph` |
| `BidirectionalGraph<TVertex, TEdge>` | `DirectedAdjacencyGraph`; `InEdges` exists but scans all edges, see below |
| `UndirectedGraph<TVertex, TEdge>` | `Graph.CreateUndirected<TVertex, TEdge>(edges)`, which returns an `UndirectedGraph` |
| `Edge<TVertex>`, `SEdge<TVertex>` | `Edge<TVertex>`, or tuples such as `("A", "B")` with `Graph.CreateDirected<string>` |
| `TaggedEdge<TVertex, TTag>` | your own record or record struct that implements `IEdge<TVertex>` |
| an `IEqualityComparer<TVertex>` per graph | the same, passed to the factory and exposed as `VertexComparer`; algorithms take none of their own |

## Algorithms

| QuikGraph | Net.Code.Graph |
|---|---|
| `BreadthFirstSearchAlgorithm`, `DepthFirstSearchAlgorithm` with `Compute` and events | `BreadthFirst(start)`, `DepthFirst(start)`: the visit order |
| `ShortestPathsDijkstra(weight, source)` | `Dijkstra(source, weight)`, or `ShortestPath(source, target, weight)` for one path |
| `ShortestPathsAStar(weight, heuristic, source)` | `AStar(source, goal, weight, heuristic)` |
| `ShortestPathsBellmanFord(weight, source)` | `BellmanFord(source, weight)`, with `HasNegativeCycle` |
| `ShortestPathsDag(weight, source)` | `DagShortestPaths(source, weight)` |
| `FloydWarshallAllShortestPathAlgorithm` | `FloydWarshall(weight)`, or `Johnson(weight)` for sparse graphs |
| `TopologicalSort()`, which throws `NonAcyclicGraphException` | `TopologicalSort()`, which returns `HasCycle` and the vertices it could not place |
| `IsDirectedAcyclicGraph()` | `TopologicalSort().HasCycle` is `false` |
| `StronglyConnectedComponents(dictionary)`, `WeaklyConnectedComponents(dictionary)` | `StronglyConnectedComponents()`, `WeaklyConnectedComponents()`: a result instead of a filled dictionary |
| `ConnectedComponents(dictionary)` on an undirected graph | `ConnectedComponents()` |
| `MinimumSpanningTreeKruskal(weight)`, `MinimumSpanningTreePrim(weight)` | `KruskalMinimumSpanningForest(weight)`, `PrimMinimumSpanningForest(weight)`, with `TotalWeight` |
| `MaximumFlow(capacity, source, sink, out predecessors, edgeFactory, ...)` | `EdmondsKarpMaxFlow(source, sink, capacity)`, with the minimum cut |
| `OddVertices()` | `Degrees()`, filtered on odd values; or `HasEulerianPath()` |
| `SerializeToGraphML`, `DeserializeFromGraphML` | `GraphMlSerializer` |
| `ToGraphviz()` | `DotSerializer.WriteDirected` and `WriteUndirected` in the `Net.Code.Graph.Graphviz` package |

The [algorithm catalogue](ALGORITHMS.md) lists everything Net.Code.Graph offers, including families QuikGraph does not have, such as matching, coloring, PageRank, centrality, eccentricity and implicit search.

## Behaviour that differs

Results are objects, not delegates. A shortest-path result answers `DistanceTo`, `PathTo` and `IsReachable` for every vertex, and returns `null` instead of `false` with an `out` parameter when there is no path. Results are immutable and stay valid after the graph changes.

Weights are generic. Shortest paths and spanning trees compute in the type the selector returns, `int`, `long`, `decimal` or `double`, with checked arithmetic, so an overflow throws instead of wrapping. Flow and distance measurements use `double`.

There are no algorithm objects, no events such as `DiscoverVertex` or `ExamineEdge`, and no vertex colors. When you need to act during a search, use [implicit search](IMPLICIT_SEARCH.md) with your own neighbour function, or take the result and process it afterwards. Traversals start from one vertex; QuikGraph's mode that walks every component has no counterpart.

Incoming edges are not indexed. `InEdges` on a directed graph scans every edge, where QuikGraph's `BidirectionalGraph` keeps them per vertex. Algorithms that need incoming edges build their own reverse index once, so this matters only when your code calls `InEdges` in a loop.

Ties are resolved the same way on every run: in vertex and edge insertion order. QuikGraph is usually deterministic too, but does not promise a particular order, so results can differ where several answers are equally good.

## Not available yet

Condensation of strongly connected components into a graph, transitive closure and reduction, incremental connected components, maximum flow algorithms other than Edmonds-Karp, and the Data, MSAGL and Petri packages have no counterpart. [What's next](ROADMAP.md) lists what is planned.

## See also

- [Performance](PERFORMANCE.md) compares the two libraries in BenchmarkDotNet
- [How graphs work](GRAPH_MODEL.md)
