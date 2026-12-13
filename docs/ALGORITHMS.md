# Algorithm catalog

Every algorithm in Net.Code.Graph except [implicit search](IMPLICIT_SEARCH.md), which is the static class `Search`, is an extension method on a graph interface, and `using Net.Code.Graph;` brings all of them into scope. This page lists them all, with the graph kind each accepts, the weight type it reads, what it returns and what it costs. `V` is the number of vertices and `E` the number of edges. The linked pages give the details and the exceptions.

A weight of "any number" means any type that implements `INumber<T>`, such as `int`, `long`, `double` or `decimal`; the result uses the same type. A dash means the method reads no weights.

## Traversal

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`BreadthFirst(start)`](TRAVERSAL.md) | both | – | visit order | `O(V + E)` |
| [`DepthFirst(start)`](TRAVERSAL.md) | both | – | visit order | `O(V + E)` |

## Shortest paths

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`ShortestPath(source, target)`](SHORTEST_PATHS.md) | both | – (edges count 1) | path or `null` | `O(V + E)` |
| [`ShortestPath(source, target, weight)`](SHORTEST_PATHS.md) | both | any number, ≥ 0 | path or `null` | `O((V + E) log V)` |
| [`ShortestPaths(source)`, `ShortestPaths(source, weight)`](SHORTEST_PATHS.md) | both | none, or any number ≥ 0 | paths to every vertex | `O(V + E)`, or `O((V + E) log V)` |
| [`Dijkstra(source, weight)`](SHORTEST_PATHS.md) | both | any number, ≥ 0 | paths to every vertex | `O((V + E) log V)` |
| [`AStar(source, goal, weight, heuristic)`](SHORTEST_PATHS.md) | both | any number, ≥ 0 | paths to settled vertices | `O((V + E) log V)` |
| [`BellmanFord(source, weight)`](SHORTEST_PATHS.md) | directed | any number | paths and negative cycles | `O(V · E)` |
| [`DagShortestPaths(source, weight)`](SHORTEST_PATHS.md) | directed, acyclic | any number | paths to every vertex | `O(V + E)` |
| [`FloydWarshall(weight)`](SHORTEST_PATHS.md) | directed | any number | distances between all pairs | `O(V³)` |
| [`Johnson(weight)`](SHORTEST_PATHS.md) | directed | any number | distances between all pairs | `O(V · (V + E) log V)` |
| [`Search.BreadthFirst`, `Search.Dijkstra`, `Search.AStar`](IMPLICIT_SEARCH.md) | none: a neighbor function | none, or any number ≥ 0 | path to a goal | `O((N + M) log N)` for what is explored |

## Structure

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`TopologicalSort()`](STRUCTURE_ANALYSIS.md) | directed | – | order, or the vertices on and behind cycles | `O(V + E)` |
| [`WeaklyConnectedComponents()`](STRUCTURE_ANALYSIS.md) | directed | – | components | `O(V + E)` |
| [`StronglyConnectedComponents()`](STRUCTURE_ANALYSIS.md) | directed | – | components | `O(V + E)` |
| [`ConnectedComponents()`](STRUCTURE_ANALYSIS.md) | undirected | – | components | `O(V + E)` |
| [`ArticulationPoints()`, `Bridges()`, `AnalyzeConnectivity()`](STRUCTURE_ANALYSIS.md) | undirected | – | cut vertices, bridges | `O(V + E)` |
| [`EulerianTraversal()`, `HasEulerianPath()`, `HasEulerianCircuit()`](STRUCTURE_ANALYSIS.md) | undirected | – | path through every edge | `O(V + E)` |

## Spanning trees and flow

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`KruskalMinimumSpanningForest(weight)`](MINIMUM_SPANNING_TREES.md) | undirected | any number | edges and total | `O(E log E)` |
| [`PrimMinimumSpanningForest(weight)`](MINIMUM_SPANNING_TREES.md) | undirected | any number | edges and total | `O(E log E)` |
| [`EdmondsKarpMaxFlow(source, sink, capacity)`](MAX_FLOW_MIN_CUT.md) | directed | `double`, ≥ 0 | flow value, edge flows, minimum cut | `O(V · E²)` |

## Matching and coloring

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`GreedyMaximalMatching()`](MATCHING_AND_COLORING.md) | undirected | – | maximal matching | `O(V + E)` |
| [`HopcroftKarpMaximumBipartiteMatching(isLeft)`](MATCHING_AND_COLORING.md) | undirected, bipartite | – | maximum matching | `O(V · E)` |
| [`GreedyColoring()`](MATCHING_AND_COLORING.md) | undirected | – | a color per vertex | `O(V + E)` |

## Measurements and ranking

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`Degree`, `Degrees`, `InDegree`, `OutDegree`, `InDegrees`, `OutDegrees`](MEASUREMENTS.md) | both | – | counts | `O(V + E)` |
| [`Eccentricity(vertex, weight)`](MEASUREMENTS.md) | both | `double`, ≥ 0 | distance | `O((V + E) log V)` |
| [`Radius`, `Diameter`, `DistanceMetrics`](MEASUREMENTS.md) | both | `double`, ≥ 0 | distances and centers | `O(V · (V + E) log V)` |
| [`EdgeConnectivity()`, `VertexConnectivity()`, `ConnectivityResilience()`](MEASUREMENTS.md) | undirected | – | counts | `O(V³ · E²)` worst case |
| [`PageRank(options)`](RANKING.md) | both | – | score per vertex | `O((V + E) · k)` for `k` iterations |
| [`CentralityMetrics()`](RANKING.md) | both | – | closeness and betweenness | `O(V · (V + E))` |

## Communities

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`Leiden(resolution, theta, seed)`](COMMUNITIES.md) | undirected | optional `double`, ≥ 0 | connected communities and modularity | `O(V + E)` per round, a few rounds |
| [`Louvain(resolution, seed)`](COMMUNITIES.md) | undirected | optional `double`, ≥ 0 | communities and modularity | `O(V + E)` per round, a few rounds |
| [`LabelPropagation(seed, maxIterations)`](COMMUNITIES.md) | undirected | optional `double`, ≥ 0 | communities and modularity | `O((V + E) · k)` for `k` rounds |
| [`Modularity(communities, resolution)`](COMMUNITIES.md) | undirected | optional `double`, ≥ 0 | modularity of a partition | `O(V + E)` |

## The grouped entry point

`graph.Algorithms()` groups the same methods by family, which helps when you are browsing with IntelliSense, under shorter names: `graph.Algorithms().ShortestPath().Dijkstra(...)`, `graph.Algorithms().Flow().EdmondsKarp(...)`, `Matching().HopcroftKarp(...)`, `SpanningTrees().Kruskal(...)`, `Communities().Leiden(...)` and so on. It adds no algorithms of its own. On undirected graphs it has no `Traversal()` or `ShortestPath()` group; call the extension methods directly.

## See also

- [Complexity](COMPLEXITY.md) for the cost of the graph operations themselves
- [What's next](ROADMAP.md) for the algorithms that are planned
