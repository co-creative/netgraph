# ADR 0003: Id-Indexed Core, Generic Costs and Graph-Owned Vertex Identity

## Context

The first implementation stored each graph as a `Dictionary<TVertex, List<TEdge>>`, and every algorithm allocated its own dictionaries and hash sets keyed by `TVertex`. Phase `P19` aims for the best measured performance among .NET graph libraries without giving up the scenario-first API. The baseline benchmarks (`docs/PERFORMANCE.md`) showed three problems. Building a graph was 2.7 times slower than QuikGraph. Prim's algorithm was 1.3 times slower than QuikGraph. `StronglyConnectedComponents` crashed with a stack overflow on a 100,000-vertex cycle because it recursed once per vertex.

A randomized differential test against a frozen copy of the old algorithms exposed a correctness bug. Algorithms built their visited sets with `EqualityComparer<TVertex>.Default` unless the caller passed a comparer again through an options object. A graph created with a custom comparer, for example a case-insensitive one, therefore produced wrong traversal orders and paths. Separately, `UndirectedGraph.AddEdge` detected self-loops with the default comparer instead of the graph's comparer.

## Decision

1. **Dense ids inside the graph.** `DirectedAdjacencyGraph` and `UndirectedGraph` give every vertex an `int` id in insertion order, through one dictionary that uses the graph's comparer. Edges get ids in insertion order. Per-vertex adjacency is kept as linked chains in flat arrays, so adding an edge costs O(1) and allocates nothing per vertex.
2. **A cached compressed-sparse-row snapshot for algorithms.** Algorithms work on an internal, immutable `Topology` made of offsets, neighbour ids and edge ids. The graph builds it on first use and keeps it until the next mutation, so repeated queries on an unchanged graph pay for it once. Graph implementations from outside the library get a topology built on the fly through the public interfaces.
3. **The graph owns vertex identity.** `IReadOnlyDirectedGraph` and `IReadOnlyUndirectedGraph` expose `VertexComparer`. Every `vertexComparer` parameter, `ShortestPathOptions`, `TraversalOptions` and `PageRankOptions.VertexComparer` was removed: one graph, one definition of equality.
4. **Generic costs.** Shortest-path algorithms take `Func<TEdge, TCost>` with `TCost : struct, INumber<TCost>`, and the cost type is inferred from the selector. Additions are `checked`, so integer overflow throws instead of returning a wrong path. "Unreachable" is a `null` distance (`DistanceTo` returns `TCost?`), not `double.PositiveInfinity`.
5. **Paths are first-class.** `GraphPath<TVertex, TEdge, TCost>` is the list of its vertices and also carries `Edges`, which tells parallel edges apart, and `Cost`. `ShortestPath(source, target[, weight])` returns one directly, and stops the search as soon as the target is settled.
6. **No recursion.** Depth-first search and Kosaraju's strongly connected components run iteratively on explicit array stacks.
7. **Determinism is kept.** The priority queue is a 4-ary heap keyed by (cost, insertion sequence), which reproduces the old (distance, sequence) tie-breaking exactly. Every vertex order, distance, chosen path, negative-cycle set and component order was verified against the frozen implementation on 600 random multigraphs (with parallel edges, self-loops, zero weights and many ties) for `int`, `string`, record-struct and class-with-comparer vertices.

## Behaviour changes

- `GetDistance(v)` returning `double.PositiveInfinity` became `DistanceTo(v)` returning `null`. All-pairs results use `DistanceBetween(s, t)`.
- `TryGetPath` returns a `GraphPath` (still an `IReadOnlyList<TVertex>`), and `BellmanFordResult.NegativeCycleVertices` is an ordered `IReadOnlyList<TVertex>`.
- A* reports only vertices settled before the goal. It used to also expose tentative distances, which were not final.
- `Distances` dictionaries enumerate in vertex insertion order. They used to enumerate in discovery order.
- Exception parameter names follow the real parameter names: `start`, `weight`, `heuristic`.
- With a negative cycle and integer costs, Floyd-Warshall can overflow. It then stops relaxing and reports `HasNegativeCycle`, because the distances have no meaning at that point.
- Graphs do not yet support removing vertices or edges; dense ids make that a planned extension with tombstones, not part of this change.

## Addendum: discoverability

The algorithm extension classes (`ShortestPathExtensions`, `TraversalExtensions` and the others) moved from the `Net.Code.Graph.Algorithms.*` namespaces into `Net.Code.Graph`. One `using Net.Code.Graph;` now reaches every algorithm, which is what a reader of the quickstart expects. Result types keep their namespaces; callers mostly hold them in `var` and never name them. Code that called the extension classes by their full name must drop the `Algorithms.*` segment.

`Edge<TVertex>` gained an implicit conversion from a `(source, target)` tuple, so `Graph.CreateDirected<int>([(1, 2), (2, 3)])` builds a graph without `new(...)` per edge. QuikGraph has no equivalent.

## Addendum: spanning trees

Kruskal and Prim moved to the core with generic weights (`MinimumSpanningForestResult<TVertex, TEdge, TCost>`, `TotalWeight` of type `TCost`) and a selector parameter named `weight`, like shortest paths. The parameter in `ArgumentOutOfRangeException` changes from `weightSelector` to `weight`. The chosen edges, their order, the total and the component count are unchanged, which differential tests against the frozen implementation check.

## Addendum: facade names and read-only results

The facade (`graph.Algorithms().ShortestPath()`, `.Coloring()`, `.Matching()` and the others) and the extension methods name the same algorithms differently on purpose. An extension method stands alone in IntelliSense, so it carries the whole name: `GreedyColoring`, `KruskalMinimumSpanningForest`, `ConnectivityResilience`. A facade member is always read after the group that holds it, so it drops the noun the group already supplies: `Coloring().Greedy()`, `SpanningTrees().Kruskal(...)`, `Resilience().Connectivity()`. `ShortestPath().Between(a, b)` follows the same rule. The extension is `ShortestPath(a, b)`, and repeating it would give `ShortestPath().ShortestPath(a, b)`. Members whose name holds nothing the group supplies, such as `Structure().TopologicalSort()` or `ShortestPath().Dijkstra(...)`, keep the extension's name.

Three facade members broke the rule and were renamed: `Matching().GreedyMaximalMatching()` became `Matching().GreedyMaximal()`, `Matching().HopcroftKarpMaximumBipartiteMatching(...)` became `Matching().HopcroftKarp(...)`, and `Flow().EdmondsKarpMaxFlow(...)` became `Flow().EdmondsKarp(...)`. The extension methods keep their full names.

`AllPairsShortestPathResult.PathBetween` and `TryGetPath` still return the vertices of a path (`IReadOnlyList<TVertex>`), while single-source results return a `GraphPath` with edges and cost. Returning a `GraphPath` needs the edge type on the result, `AllPairsShortestPathResult<TVertex, TEdge, TCost>`, and an edge for every hop. The Floyd-Warshall and Johnson kernels in `Core/ShortestPathCore.cs` declare the two-parameter type as their return type and keep only the next vertex of each hop. This change was made while `Core` was being changed for vertex removal and was kept out of `Core` to avoid conflicting edits, so the kernels could not change. The only alternative that leaves `Core` alone is a second public result type that wraps the kernel output, the topology and the weight selector, and picks the cheapest edge for each hop. It would duplicate the all-pairs API for one release. The alignment is therefore deferred, not rejected, and tracked as `P19.13` in the implementation checklist.

Collections exposed by results are now read-only views. Before this change, a caller could cast `SearchResult.Path`, `GraphPath.Vertices`, `MinimumSpanningForestResult.Edges` and similar properties back to an array, `List<T>`, `HashSet<T>` or `Dictionary<TKey, TValue>` and change the result, including cached paths that later readers share. Each result now wraps its collections once, when it is created or when they are first read, so reads do not allocate. A cast to `T[]` now fails, and a cast to `IList<T>`, `ICollection<T>` or `IDictionary<TKey, TValue>` gives a collection whose mutators throw `NotSupportedException`.

## Addendum: flow, matching, coloring, measurements, ranking, resilience and Eulerian traversal

These families moved to the core one at a time. Before each move, the dictionary-based implementation was copied into the test project (`Oracles/Legacy*.cs`), and randomized differential tests compare it with the new code on several hundred multigraphs with parallel edges, self-loops and isolated vertices, for `int`, `string`, record-struct and class vertices with a custom comparer. Results, their order, tie-breaking and exceptions are unchanged, with the exceptions listed here.

- **Flow partitions use the graph's comparer.** `EdmondsKarpMaxFlow` built its sink partition and its minimum cut by testing membership in an array of the source partition with `Enumerable.Contains`, which uses the default equality of `TVertex`, not the graph's comparer. When the caller passed a source vertex that was equal to the graph's vertex but a different instance, as a custom comparer allows, that vertex appeared in both partitions and the edges leaving it were missing from the minimum cut. The source partition also held the caller's instance instead of the graph's. The core uses vertex ids, so the source vertex is in the source partition only, as the graph's instance, and its edges are in the cut. The oracle carries the same fix, marked in its code, so the differential tests compare everything else.
- **Distance measurements call the weight selector once per edge, up front.** `Eccentricity`, `Radius`, `Diameter` and `DistanceMetrics` used to call the selector each time a search examined an edge, which for `DistanceMetrics` meant once per edge and source. They now call it once for every edge, in insertion order, before searching, so that the searches can run in parallel without calling user code from several threads. A weight is still validated only when a search examines its edge, so the same `ArgumentOutOfRangeException` is thrown in the same cases, and the parallel run reports the error of the first failing source, as a sequential run does. The difference shows only when the selector has side effects, or throws its own exception for an edge that no search reaches.

## Consequences

Algorithms hash each vertex argument once, at the boundary, and then work on plain arrays. Results store arrays and translate ids back to vertices only when they are read. The cost is a stricter contract: the vertex comparer is fixed when the graph is created, and code that relied on infinite distances must check for `null` instead.
