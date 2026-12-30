<!-- Generated from docs/COMING_FROM_QUIKGRAPH.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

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
| `BidirectionalGraph<TVertex, TEdge>` | `DirectedAdjacencyGraph`, which answers `InEdges` from an index, see below |
| `UndirectedGraph<TVertex, TEdge>` | `Graph.CreateUndirected<TVertex, TEdge>(edges)`, which returns an `UndirectedGraph` |
| `Edge<TVertex>`, `SEdge<TVertex>` | `Edge<TVertex>`, or tuples such as `("A", "B")` with `Graph.CreateDirected<string>` |
| `TaggedEdge<TVertex, TTag>` | your own record or record struct that implements `IEdge<TVertex>` |
| the vertex type's default equality | an optional `IEqualityComparer<TVertex>` on the factory, exposed as `VertexComparer`; algorithms take none of their own |

## Algorithms

| QuikGraph | Net.Code.Graph |
|---|---|
| `BreadthFirstSearchAlgorithm`, `DepthFirstSearchAlgorithm` with `Compute` and events | `BreadthFirst(start)`, `DepthFirst(start)`: the visit order |
| `ShortestPathsDijkstra(weight, source)` | `Dijkstra(source, weight)`, or `ShortestPath(source, target, weight)` for one path |
| `ShortestPathsAStar(weight, heuristic, source)` | `AStar(source, goal, weight, heuristic)` |
| `ShortestPathsBellmanFord(weight, source, out hasNegativeCycle)` | `BellmanFord(source, weight)`, with `HasNegativeCycle` on the result |
| `ShortestPathsDag(weight, source)` | `DagShortestPaths(source, weight)` |
| `FloydWarshallAllShortestPathAlgorithm` | `FloydWarshall(weight)`, or `Johnson(weight)` for sparse graphs |
| `RankedShortestPathHoffmanPavley(weight, source, target, k)` | `KShortestPaths(source, target, k, weight)`, Yen's algorithm; also on undirected graphs, with ties in a fixed order ([decision](https://github.com/co-creative/netgraph/blob/master/dev/decisions/0009-k-shortest-paths-with-yen.md)) |
| `TopologicalSort()`, which throws `NonAcyclicGraphException` | `TopologicalSort()`, which returns `HasCycle` and the vertices it could not place |
| `IsDirectedAcyclicGraph()` | `TopologicalSort().HasCycle` is `false` |
| `StronglyConnectedComponents(dictionary)`, `WeaklyConnectedComponents(dictionary)` | `StronglyConnectedComponents()`, `WeaklyConnectedComponents()`: a result instead of a filled dictionary |
| `ConnectedComponents(dictionary)` on an undirected graph | `ConnectedComponents()` |
| `IncrementalConnectedComponents()`, which follows the graph's edge events | `IncrementalConnectedComponents()`: a union-find structure with `AddEdge`, `AreConnected` and `ComponentCount`; edges go to the structure, which does not watch the graph |
| `CondensateStronglyConnected<TVertex, TEdge, TGraph>()` | `Condensation()`: the components and an acyclic graph of component indices whose edges keep the original edges |
| `CondensateWeaklyConnected<TVertex, TEdge, TGraph>()` | `Condensation(ComponentKind.Weak)` |
| `CondensateEdges(vertexPredicate)` | `MergePaths(keep)`, which never passes a hidden vertex twice, where QuikGraph can when hidden vertices form a cycle |
| `ComputeTransitiveClosure(edgeFactory)`, `ComputeTransitiveReduction()` | `TransitiveClosure()` or `TransitiveClosure(edgeFactory)`, `TransitiveReduction()`, which throws on a cycle ([decision](https://github.com/co-creative/netgraph/blob/master/dev/decisions/0010-condensation-and-transitive-graphs.md)) |
| `OfflineLeastCommonAncestor(root, pairs)` | `LowestCommonAncestors(root, pairs)`, on directed and undirected trees |
| `EulerianTrailAlgorithm`, `IsEulerianGraphAlgorithm` | `EulerianTraversal()`, `HasEulerianPath()`, `HasEulerianCircuit()`, on directed and undirected graphs |
| `EulerianTrailAlgorithm` with temporary edges | `EulerianTrailCover()`: the fewest trails, without changing the graph |
| `HungarianAlgorithm(costs)` | `Assignment.Hungarian(costs)`, generic over the cost type |
| `MaximumCliqueAlgorithmBase` | `MaximalCliques()`, `MaximumClique()` |
| `MinimumVertexCoverApproximationAlgorithm` | `ApproximateMinimumVertexCover()`, which picks edges in insertion order instead of at random |
| `RandomWalkAlgorithm` with an edge chain | `RandomWalk(start, steps, seed)`, or `RandomWalk(start, steps, weight, seed)` for weight-proportional steps; `VanishingRandomWalk(start, steps, factor)` and `RoundRobinWalk(start, steps)` for the other chains |
| `CyclePoppingRandomTreeAlgorithm`, `TreeCyclePoppingRandom(root)` | `RandomSpanningTree(root)` on a directed graph, which throws when a vertex cannot reach the root, where QuikGraph may not end; `RandomSpanningForest()` on an undirected one |
| `TSP<TVertex, TEdge, TGraph>`, a branch-and-bound search | `OptimalTravelingSalesmanTour(weight, options)`, with a time limit and a lower bound, on undirected graphs; it may pass a vertex twice, so it also answers for graphs without a Hamiltonian cycle. `ApproximateTravelingSalesmanTour(weight)` is the fast heuristic |
| `IsHamiltonianGraphAlgorithm`, a yes or no | `HamiltonianCycle(options)`, which returns the cycle, on directed and undirected graphs |
| `KernighanLinAlgorithm(graph, iterations)` | `KernighanLinBisection(seed)`, which runs passes until one gains nothing |
| `MinimumSpanningTreeKruskal(weight)`, `MinimumSpanningTreePrim(weight)` | `KruskalMinimumSpanningForest(weight)`, `PrimMinimumSpanningForest(weight)`, with `TotalWeight` |
| `MaximumFlow(capacity, source, sink, out predecessors, edgeFactory, ...)` | `EdmondsKarpMaxFlow(source, sink, capacity)`, with the minimum cut |
| `OddVertices()` | on an undirected graph, `Degrees()` filtered on odd values, or `HasEulerianPath()`; on a directed graph, `InDegrees()` and `OutDegrees()` |
| `SerializeToGraphML`, `DeserializeFromGraphML` | `GraphMlSerializer` |
| `ToGraphviz()` | `DotSerializer.WriteDirected` and `WriteUndirected` in `Net.Code.Graph.Serialization.Dot` |
| `ToMsaglGraph()` and `CreateMsaglPopulator()` (QuikGraph.MSAGL), which build the drawing graph of the viewers of Microsoft Automatic Graph Layout (MSAGL) | `ComputeLayout()` in the `Net.Code.Graph.Msagl` package, which returns the computed layout, and `ToGeometryGraph()` for MSAGL's layout graph. There is no export to MSAGL's drawing graph. See [Layout with MSAGL](https://co-creative.github.io/netgraph/MSAGL.md). |

The [algorithm catalog](ALGORITHMS.md) lists everything Net.Code.Graph offers, including families QuikGraph does not have: closeness and betweenness centrality, eccentricity, radius and diameter, and connectivity resilience.

## Behavior that differs

Results are objects, not delegates. A shortest-path result answers `DistanceTo`, `PathTo` and `IsReachable` for every vertex. `PathTo` and `DistanceTo` return `null` when there is no path, and `TryGetPath` and `TryGetDistance` follow the `Try` pattern. Results are immutable and stay valid after the graph changes.

Weights are generic. Shortest paths and spanning trees compute in the type the selector returns, `int`, `long`, `decimal` or `double`, with checked arithmetic, so an overflow throws instead of wrapping. Flow and distance measurements use `double`.

There are no algorithm objects, no events such as `DiscoverVertex` or `ExamineEdge`, and no vertex colors. When you need to act during a search, use [implicit search](IMPLICIT_SEARCH.md) with your own neighbor function, or take the result and process it afterwards. Traversals start from one vertex; QuikGraph's mode that walks every component has no counterpart.

`InEdges` is answered from an incoming-edge index that is rebuilt on the first call after a change, in `O(V + E)`; after that, each call costs the in-degree. Code that alternates edits with `InEdges` calls pays the rebuild each time, where QuikGraph's `BidirectionalGraph` updates its index on every edit. A custom graph that implements the interface without an index scans all edges.

Ties are resolved the same way on every run: in vertex and edge insertion order. QuikGraph is usually deterministic too, but does not promise a particular order, so results can differ where several answers are equally good.

## Not available

A few QuikGraph features have no counterpart, and none is planned. Flow augmentors and balancing are building blocks that QuikGraph needs to turn a matching or a flow problem with several sources into one with a single source and sink; `HopcroftKarpMaximumBipartiteMatching` solves matching directly, and for several sources you add one vertex with an edge to each. The Data package (graphs of database schemas) and the Petri package (Petri nets) are not graph algorithms. An exact traveling salesman search exists for undirected graphs only.

## See also

- [Performance](https://co-creative.github.io/netgraph/PERFORMANCE.md) compares the two libraries in BenchmarkDotNet
- [How graphs work](GRAPH_MODEL.md)
