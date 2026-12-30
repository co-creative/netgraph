<!-- Generated from docs/ALGORITHMS.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# Algorithm catalog

Every algorithm in Net.Code.Graph except [implicit search](IMPLICIT_SEARCH.md), which is the static class `Search`, and the [assignment problem](https://co-creative.github.io/netgraph/ASSIGNMENT.md), which is the static class `Assignment`, is an extension method on a graph interface, and `using Net.Code.Graph;` brings all of them into scope. This page lists them all, with the graph kind each accepts, the weight type it reads, what it returns and what it costs. `V` is the number of vertices and `E` the number of edges. The linked pages give the details and the exceptions.

A weight of "any number" means any type that implements `INumber<T>`, such as `int`, `long`, `double` or `decimal`; the result uses the same type. A dash means the method reads no weights.

## Traversal

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`BreadthFirst(start)`](https://co-creative.github.io/netgraph/TRAVERSAL.md) | both | – | visit order | `O(V + E)` |
| [`DepthFirst(start)`](https://co-creative.github.io/netgraph/TRAVERSAL.md) | both | – | visit order | `O(V + E)` |
| [`RandomWalk(start, steps, seed)`, `RandomWalk(start, steps, weight, seed)`](https://co-creative.github.io/netgraph/TRAVERSAL.md#random-walks) | both | none, or `double` ≥ 0 | visited vertices and edges | `O(V + E + k)` for `k` steps, `O(k log d)` with weights |
| [`VanishingRandomWalk(start, steps, factor)`, `RoundRobinWalk(start, steps)`](https://co-creative.github.io/netgraph/TRAVERSAL.md#random-walks) | both | none, or `double` ≥ 0 | visited vertices and edges | `O(V + E + k d)`, or `O(V + k)` for round robin |

## Shortest paths

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`ShortestPath(source, target)`](SHORTEST_PATHS.md) | both | – (edges count 1) | path or `null` | `O(V + E)` |
| [`ShortestPath(source, target, weight)`](SHORTEST_PATHS.md) | both | any number, ≥ 0 | path or `null` | `O((V + E) log V)` |
| [`ShortestPaths(source)`, `ShortestPaths(source, weight)`](SHORTEST_PATHS.md) | both | none, or any number ≥ 0 | paths to every vertex | `O(V + E)`, or `O((V + E) log V)` |
| [`BidirectionalShortestPath(source, target, weight)`](SHORTEST_PATHS.md#searching-from-both-ends) | both | any number, ≥ 0 | path or `null` | `O((V + E) log V)` |
| [`KShortestPaths(source, target, k)`, `KShortestPaths(source, target, k, weight)`](SHORTEST_PATHS.md#alternative-routes-k-shortest-paths) | both | none, or any number ≥ 0 | up to `k` loopless paths, cheapest first | `O(k · V · (V + E) log V)` |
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
| [`Condensation()`, `Condensation(kind)`](STRUCTURE_ANALYSIS.md#condensation) | directed | – | components and the acyclic graph between them | `O(V + E)` |
| [`MergePaths(keep)`](STRUCTURE_ANALYSIS.md#hiding-vertices-keeping-their-paths) | directed | – | the kept vertices, with an edge for every path through hidden ones | length of the paths |
| [`TransitiveClosure()`, `TransitiveClosure(edgeFactory)`](STRUCTURE_ANALYSIS.md#transitive-closure-and-reduction) | directed | – | a new graph with an edge for every reachable pair | `O(V · E / 64 + V²)` |
| [`TransitiveReduction()`](STRUCTURE_ANALYSIS.md#transitive-closure-and-reduction) | directed, acyclic | – | a new graph with the fewest edges that keep reachability | `O(V · E / 64 + E log E)` |
| [`ConnectedComponents()`](STRUCTURE_ANALYSIS.md) | undirected | – | components | `O(V + E)` |
| [`IncrementalConnectedComponents()`](STRUCTURE_ANALYSIS.md#components-that-grow) | both | – | components that follow added edges | `O(α(V))` per edge or query |
| [`LowestCommonAncestors(root, pairs)`](STRUCTURE_ANALYSIS.md#lowest-common-ancestors) | both, a tree | – | the lowest common ancestor of each pair | `O(V + E + P · α(V))` |
| [`ArticulationPoints()`, `Bridges()`, `AnalyzeConnectivity()`](STRUCTURE_ANALYSIS.md) | undirected | – | cut vertices, bridges | `O(V + E)` |
| [`EulerianTraversal()`, `HasEulerianPath()`, `HasEulerianCircuit()`](STRUCTURE_ANALYSIS.md) | both | – | path through every edge | `O(V + E)` |
| [`EulerianTrailCover()`](STRUCTURE_ANALYSIS.md#cut-vertices-bridges-and-eulerian-paths) | both | – | the fewest trails over every edge | `O(V + E)` |
| [`Bipartition()`](STRUCTURE_ANALYSIS.md#two-sides-the-bipartite-test) | undirected | – | two sides, or an odd cycle | `O(V + E)` |

## Spanning trees and flow

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`RandomSpanningForest(weight, seed)`](https://co-creative.github.io/netgraph/MINIMUM_SPANNING_TREES.md#a-random-spanning-tree) | undirected | none, or `double` ≥ 0 | a random spanning tree per component | about `O(V + E)` when well connected |
| [`RandomSpanningTree(root, weight, seed)`](https://co-creative.github.io/netgraph/MINIMUM_SPANNING_TREES.md#a-random-spanning-tree) | directed | none, or `double` ≥ 0 | a random tree leading to the root | as above |
| [`KruskalMinimumSpanningForest(weight)`](https://co-creative.github.io/netgraph/MINIMUM_SPANNING_TREES.md) | undirected | any number | edges and total | `O(E log E)` |
| [`PrimMinimumSpanningForest(weight)`](https://co-creative.github.io/netgraph/MINIMUM_SPANNING_TREES.md) | undirected | any number | edges and total | `O(E log E)` |
| [`EdmondsKarpMaxFlow(source, sink, capacity)`](https://co-creative.github.io/netgraph/MAX_FLOW_MIN_CUT.md) | directed | `double`, ≥ 0 | flow value, edge flows, minimum cut | `O(V · E²)` |

## Matching and coloring

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`GreedyMaximalMatching()`](https://co-creative.github.io/netgraph/MATCHING_AND_COLORING.md) | undirected | – | maximal matching | `O(V + E)` |
| [`HopcroftKarpMaximumBipartiteMatching(isLeft)`](https://co-creative.github.io/netgraph/MATCHING_AND_COLORING.md) | undirected, bipartite | – | maximum matching | `O(V · E)` |
| [`GreedyColoring()`](https://co-creative.github.io/netgraph/MATCHING_AND_COLORING.md) | undirected | – | a color per vertex | `O(V + E)` |
| [`Assignment.Hungarian(costs)`](https://co-creative.github.io/netgraph/ASSIGNMENT.md) | none: a cost matrix | any number | a column per row at minimum total cost | `O(n² · m)` for `n ≤ m` rows and columns |

## Cliques and covers

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`MaximalCliques()`](https://co-creative.github.io/netgraph/CLIQUES.md) | undirected | – | every maximal clique, lazily | `O(3^(V/3))` worst case |
| [`MaximumClique()`](https://co-creative.github.io/netgraph/CLIQUES.md) | undirected | – | a largest clique | exponential worst case |
| [`ApproximateMinimumVertexCover()`](https://co-creative.github.io/netgraph/CLIQUES.md) | undirected | – | a vertex cover at most twice the smallest | `O(V + E)` |

## Exact answers to hard problems

These searches take exponential time in the worst case, accept a time limit and a step limit, and then return the best answer so far ([Exact answers](https://co-creative.github.io/netgraph/EXACT_ANSWERS.md)).

| Method | Graph | Weights | Result | Time |
|---|---|---|---|---|
| [`MinimumColoring(options)`](https://co-creative.github.io/netgraph/EXACT_ANSWERS.md#the-fewest-colors) | undirected | – | the fewest colors, and a lower bound | exponential |
| [`HamiltonianCycle(options)`](https://co-creative.github.io/netgraph/EXACT_ANSWERS.md#hamiltonian-cycles) | both | – | a cycle through every vertex once, or that none exists | exponential |
| [`OptimalTravelingSalesmanTour(weight, options)`](https://co-creative.github.io/netgraph/EXACT_ANSWERS.md#the-shortest-tour) | undirected, connected | `double` ≥ 0 | the shortest closed tour, and a lower bound | exponential |

## Tours and partitions

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`ApproximateTravelingSalesmanTour(weight)`](https://co-creative.github.io/netgraph/TOURS_AND_PARTITIONS.md#traveling-salesman-tours) | undirected, connected | `double` ≥ 0 | a short closed tour through every vertex | `O(V · (V + E) log V)`, then `O(V²)` per 2-opt round |
| [`KernighanLinBisection(seed)`](https://co-creative.github.io/netgraph/TOURS_AND_PARTITIONS.md#kernighanlin-bisection) | undirected | none, or `double` ≥ 0 | two halves with a small cut | `O(V² log V)` per pass, `O(V³)` worst case |

## Isomorphism

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`IsIsomorphicTo(other)`, `FindIsomorphism(other)`](https://co-creative.github.io/netgraph/ISOMORPHISM.md) | both | – | whether the graphs are isomorphic, and a vertex mapping | exponential worst case |
| [`FindSubgraphIsomorphisms(pattern)`](https://co-creative.github.io/netgraph/ISOMORPHISM.md) | both | – | every occurrence of the pattern as an induced subgraph, lazily | exponential worst case |

## Measurements and ranking

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`Degree`, `Degrees`, `InDegree`, `OutDegree`, `InDegrees`, `OutDegrees`](https://co-creative.github.io/netgraph/MEASUREMENTS.md) | both | – | counts | `O(1)` per vertex, `O(V + E)` for a dictionary |
| [`Eccentricity(vertex, weight)`](https://co-creative.github.io/netgraph/MEASUREMENTS.md) | both | `double`, ≥ 0 | distance | `O((V + E) log V)` |
| [`Radius`, `Diameter`, `DistanceMetrics`](https://co-creative.github.io/netgraph/MEASUREMENTS.md) | both | `double`, ≥ 0 | distances and centers | `O(V · (V + E) log V)` |
| [`EdgeConnectivity()`, `VertexConnectivity()`, `ConnectivityResilience()`](https://co-creative.github.io/netgraph/MEASUREMENTS.md) | undirected | – | counts | `O(δ² · V · (V + E))`, δ the minimum degree |
| [`PageRank(options)`](https://co-creative.github.io/netgraph/RANKING.md) | both | – | score per vertex | `O((V + E) · k)` for `k` iterations |
| [`CentralityMetrics()`](https://co-creative.github.io/netgraph/RANKING.md) | both | – | closeness and betweenness | `O(V · (V + E))` |

## Communities

| Method | Graph | Weight | Returns | Time |
|---|---|---|---|---|
| [`Leiden(resolution, theta, seed)`](https://co-creative.github.io/netgraph/COMMUNITIES.md) | undirected | optional `double`, ≥ 0 | connected communities and modularity | `O(V + E)` per round, a few rounds |
| [`Louvain(resolution, seed)`](https://co-creative.github.io/netgraph/COMMUNITIES.md) | undirected | optional `double`, ≥ 0 | communities and modularity | `O(V + E)` per round, a few rounds |
| [`LabelPropagation(seed, maxIterations)`](https://co-creative.github.io/netgraph/COMMUNITIES.md) | undirected | optional `double`, ≥ 0 | communities and modularity | `O((V + E) · k)` for `k` rounds |
| [`Modularity(communities, resolution)`](https://co-creative.github.io/netgraph/COMMUNITIES.md) | undirected | optional `double`, ≥ 0 | modularity of a partition | `O(V + E)` |

## Generators

The static class [`GraphGenerators`](https://co-creative.github.io/netgraph/GENERATORS.md) builds graphs instead of analyzing them: paths, cycles, complete graphs, stars, grids, complete bipartite graphs, balanced trees, and seeded random graphs after the Erdős–Rényi, Barabási–Albert and Watts–Strogatz models. Each takes time proportional to the graph it builds.

## The grouped entry point

`graph.Algorithms()` groups the same methods by family, which helps when you are browsing with IntelliSense, under shorter names: `graph.Algorithms().ShortestPath().Dijkstra(...)`, `graph.Algorithms().Flow().EdmondsKarp(...)`, `Matching().HopcroftKarp(...)`, `SpanningTrees().Kruskal(...)`, `Communities().Leiden(...)`, `Cliques().Maximal()` on undirected graphs and so on. It adds no algorithms of its own. On undirected graphs it has no `Traversal()` or `ShortestPath()` group; call the extension methods directly.

## On the command line

The `graph` tool runs most of these algorithms on a graph file with `graph run <algorithm>`, including maximum flow (`max-flow`), minimum spanning trees (`spanning-tree`), maximum bipartite matching (`bipartite-matching`), all-pairs shortest paths (`all-pairs`) and the assignment problem on a cost matrix in comma-separated values (CSV) (`assignment`). [The graph command](https://co-creative.github.io/netgraph/CLI.md#run) lists every command with its options.

## See also

- [Complexity](https://co-creative.github.io/netgraph/COMPLEXITY.md) for the cost of the graph operations themselves
- [What's next](https://co-creative.github.io/netgraph/ROADMAP.md) for planned work
