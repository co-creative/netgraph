# Complexity

This page lists the time and memory cost of the in-memory graph structures and of the algorithms built on them.

## Storage model

Both graph types give every vertex a dense integer id, in insertion order, through one dictionary that uses the graph's vertex comparer. Edges get ids in insertion order too. Vertices, edges and the per-vertex adjacency chains all live in flat arrays, so a graph is a handful of arrays plus one dictionary, whatever its size. Adding a vertex or an edge never allocates a per-vertex collection.

Algorithms do not walk the adjacency chains. On first use they ask the graph for a compressed-sparse-row (CSR) snapshot: an offsets array with one entry per vertex, and parallel arrays of neighbor ids and edge ids. The graph builds the snapshot in O(V + E) and caches it until the next mutation. Running several algorithms on an unchanged graph therefore pays for the snapshot once, and each algorithm hashes only its vertex arguments, never the vertices it visits.

## DirectedAdjacencyGraph

| Operation | Complexity | Notes |
|---|---:|---|
| `AddVertex` | amortized O(1) | One dictionary insertion and an array append. |
| `ContainsVertex` | O(1) average | Dictionary lookup. |
| `AddEdge` | amortized O(1) | Endpoint lookups, then array appends and one chain link. |
| `AddEdges(edges)` | O(k) | Pre-sizes the arrays when the count is known. |
| `OutEdges(v)` | O(1) to fetch, O(k) to enumerate | `k` is the out-degree of `v`; insertion order. |
| Enumerate `Vertices` / `Edges` | O(V) / O(E) | Exposed as `IReadOnlyList<T>` views, no copy. |
| Adjacency snapshot | O(V + E), once per mutation | Built lazily by the first algorithm call. |

## UndirectedGraph

| Operation | Complexity | Notes |
|---|---:|---|
| `AddVertex` | amortized O(1) | One dictionary insertion and an array append. |
| `ContainsVertex` | O(1) average | Dictionary lookup. |
| `AddEdge` | amortized O(1) | Links the edge at both endpoints; a self-loop is linked once. |
| `AdjacentEdges(v)` | O(1) to fetch, O(k) to enumerate | `k` is the number of incident edges. |
| Enumerate `Vertices` / `Edges` | O(V) / O(E) | `IReadOnlyList<T>` views, no copy. |
| Adjacency snapshot | O(V + E), once per mutation | Every non-self edge appears at both endpoints. |

## Views

| Operation | Complexity | Notes |
|---|---:|---|
| `Reversed()`, `AsUndirected()`, `Subgraph(...)` | O(1) | Creates the view; nothing is copied. |
| `Reversed()` snapshot | O(E), once per mutation of the graph | Reuses the graph's in-adjacency; wraps each edge in a `ReversedEdge`. |
| `AsUndirected()` snapshot | O(V + E), once per mutation of the graph | Reuses the graph's both-ways adjacency, built once and shared. |
| `Subgraph(...)` snapshot | O(V + E), once per mutation of the graph | Runs each predicate once per vertex and edge. |

## Algorithms on the snapshot

| Algorithm | Time | Extra memory |
|---|---:|---:|
| `BreadthFirst`, `DepthFirst` | O(V + E) | O(V) |
| `ShortestPath(s, t)`, `ShortestPaths(s)` (unweighted) | O(V + E) | O(V) |
| `Dijkstra`, `ShortestPath(s, t, weight)`, `AStar` | O((V + E) log V) | O(V + E) heap entries at most |
| `BidirectionalShortestPath` | O((V + E) log V) | O(V + E), twice: one search per side |
| `KShortestPaths` (Yen) | O(k · V · (V + E) log V) | O(V + E) for the searches, plus the k paths and the candidate paths |
| `BellmanFord` | O(V · E) | O(V) |
| `DagShortestPaths` | O(V + E) | O(V) |
| `FloydWarshall` | O(V³) | O(V²) |
| `Johnson` | O(V · (V + E) log V) | O(V²) for the result |
| `TopologicalSort` | O(V + E) | O(V) |
| `StronglyConnectedComponents` | O(V + E) | O(V + E), reverse adjacency cached |
| `WeaklyConnectedComponents` | O(V + E) | O(V + E), two-way adjacency cached |
| `Search.*` (implicit graphs) | O((N + M) log N) for N nodes and M steps explored | O(N), or O(DenseSize) in dense mode |
| `Condensation` | O(V + E) | O(V + E) |
| `MergePaths` | the total length of the paths, exponential in the worst case | O(V + E) plus the paths |
| `TransitiveClosure` | O(V · E / 64 + V²), plus the edges of the result | O(V² / 64) words: one bit per pair of components |
| `TransitiveReduction` | O(V · E / 64 + E log E) | O(V² / 64) words: one bit per pair of vertices |
| `ConnectedComponents` (undirected) | O(V + E) | O(V) |
| `IncrementalConnectedComponents`: `AddEdge`, `AreConnected` | O(α(V)) amortized | O(V) for the structure |
| `LowestCommonAncestors` for P pairs | O(V + E + P · α(V)) | O(V + P) |
| `RandomWalk` for k steps | O(V + E + k), or O(V + E + k log d) with weights | O(V + E + k) |
| `ArticulationPoints`, `Bridges`, `AnalyzeConnectivity` | O(V + E) | O(V + E) |
| `VanishingRandomWalk` for k steps | O(V + E + k · d) | O(V + E + k) |
| `RoundRobinWalk` for k steps | O(V + k) | O(V + k) |
| `EulerianTraversal`, `EulerianTrailCover`, `HasEulerianPath`, `HasEulerianCircuit` | O(V + E) | O(V + E) |
| `Bipartition` | O(V + E) | O(V) |
| `RandomSpanningForest`, `RandomSpanningTree` | expected time of a random walk between two vertices: about O(V + E) on well-connected graphs, up to O(V · E) on others | O(V + E) |
| `KruskalMinimumSpanningForest`, `PrimMinimumSpanningForest` | O(E log E) | O(V + E) |
| `EdmondsKarpMaxFlow` | O(V · E²) | O(V + E) |
| `GreedyMaximalMatching`, `GreedyColoring` | O(V + E) | O(V) |
| `HopcroftKarpMaximumBipartiteMatching` | O(V · E) | O(V) |
| `Assignment.Hungarian` on an `n × m` matrix, `n ≤ m` | O(n² · m) | O(n + m) |
| `IsIsomorphicTo`, `FindIsomorphism`, `FindSubgraphIsomorphisms` | exponential in the worst case, after invariant checks and color refinement in O((V + E) log V) per round | O(V + E) |
| `MaximalCliques` | O(3^(V/3)) in the worst case | O(V + E), plus O(V) per level of the search |
| `MaximumClique` | exponential in the worst case, pruned by the largest clique so far | O(V + E), plus O(V) per level of the search |
| `ApproximateMinimumVertexCover` | O(V + E) | O(V) |
| `ApproximateTravelingSalesmanTour` | O(V · (V + E) log V) for the distances, then O(V²) per round of 2-opt moves | O(V²) |
| `MinimumColoring`, `HamiltonianCycle`, `OptimalTravelingSalesmanTour` | exponential in the worst case, unless `ExactSearchOptions` sets a limit | O(V · colors) for coloring, O(V + E) for the cycle, O(V²) per open branch for the tour |
| `KernighanLinBisection` | O(V² log V) per pass on typical graphs, O(V³) in the worst case; usually few passes | O(V + E) |
| `Degree`, `InDegree`, `OutDegree` | O(1), or O(degree) for `Degree` | O(1); `InDegree` builds the in-adjacency once |
| `Degrees`, `InDegrees`, `OutDegrees` | O(V + E) | O(V) |
| `Eccentricity` | O((V + E) log V) | O(V) |
| `Radius`, `Diameter`, `DistanceMetrics` | O(V · (V + E) log V), searches run in parallel from 32 vertices | O(V + E) per thread |
| `EdgeConnectivity`, `VertexConnectivity`, `ConnectivityResilience` | O(δ² · V · (V + E)), δ the minimum degree: unit-capacity flows that stop at δ, one per vertex for edges and one per non-adjacent pair among the first κ + 1 vertices for vertices | O(V + E) |
| `PageRank` | O((V + E) · k) for k iterations, each split over the processors from V + E = 40,000 | O(V + E) |
| `CentralityMetrics` | O(V · (V + E)), searches run in parallel from 128 vertices | O(V + E) per thread |
| `Louvain`, `Leiden` | O(V + E) per round of moves, a few rounds on each of a few levels | O(V + E) |
| `LabelPropagation` | O((V + E) · k) for k rounds | O(V + E) |
| `Modularity` | O(V + E) | O(V + E) |

None of these algorithms recurse, so their stack use does not grow with the depth of the graph. The [algorithm catalog](ALGORITHMS.md) gives the same costs next to each method's graph kind and weight type.

## Generators

Every generator takes time proportional to the graph it builds, and sizes the graph for its vertices and edges up front. `n` is the number of vertices and `e` the number of edges; for `BarabasiAlbert`, `m` is the number of edges each new vertex brings, and for `WattsStrogatz`, `k` is the number of ring neighbors.

| Generator | Time | Extra memory |
|---|---:|---:|
| `Path`, `DirectedPath`, `Cycle`, `DirectedCycle`, `Star`, `BalancedTree` | O(n) | O(1) |
| `Complete` | O(n²) | O(1) |
| `Grid(rows, columns)` | O(rows · columns) | O(1) |
| `CompleteBipartite(left, right)` | O(left · right) | O(1) |
| `ErdosRenyi`, `RandomDirected`, `RandomDag` | O(n + e) | O(1) |
| `BarabasiAlbert(n, m)` | O(n · m) on average | O(n · m) |
| `WattsStrogatz(n, k, β)` | O(n · k) on average | O(n · k) |

## Notes

Complexity assumes a well-behaved hash distribution from the vertex comparer. Memory for a graph is O(V + E). An undirected graph stores two adjacency slots per non-self edge. The cached snapshot adds O(V + E) on top of the graph.
