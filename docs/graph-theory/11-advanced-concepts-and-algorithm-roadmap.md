# Advanced Concepts and Algorithm Roadmap

With baseline analytics already live, which next capability should be funded first for the highest business return: better routing, stronger risk analysis, influence ranking, or structural deduplication?

## Concept

Advanced graph theory extends the baseline toolkit into algorithm families with different feasibility profiles. Eulerian problems are often tractable under degree constraints, while Hamiltonian problems are generally hard and require constrained contracts. Connectivity can be quantified beyond components with edge and vertex connectivity metrics. Coloring supports conflict-aware allocation. Isomorphism supports structural deduplication but benefits from staged invariant-first workflows before full matcher APIs.

All-pairs shortest paths expand single-source routing into full distance maps, with Floyd-Warshall preferred for dense graphs and Johnson preferred for sparse graphs with possible negative edges but no negative cycles. Ranking metrics such as PageRank and centrality families convert topology into influence scores and should be exposed with explicit convergence and normalization semantics.

## Model It with `Net.Code.Graph`

The library already exposes many advanced baselines, including articulation points, bridges, Eulerian analysis, greedy maximal and Hopcroft-Karp matching, Prim/Kruskal minimum spanning forest, Floyd-Warshall and Johnson all-pairs shortest paths, deterministic greedy coloring, edge and vertex connectivity, PageRank, and closeness/betweenness centrality.

Use a weighted directed graph for all-pairs shortest paths:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct WeightedEdge(string Source, string Target, double Weight) : IEdge<string>;

var weighted = Graph.CreateDirected<string, WeightedEdge>(
[
    new("A", "B", 2),
    new("A", "C", 5),
    new("B", "C", 1),
    new("B", "D", 2),
    new("C", "D", 1)
]);

var floyd = weighted.Algorithms().ShortestPath().FloydWarshall(edge => edge.Weight);
var johnson = weighted.Algorithms().ShortestPath().Johnson(edge => edge.Weight);
```

Use a bipartite undirected graph for maximum matching:

```csharp
using System;
using Net.Code.Graph;

var bipartite = Graph.CreateUndirected<string>(
[
    new("U1", "V1"),
    new("U1", "V2"),
    new("U2", "V2"),
    new("U2", "V3"),
    new("U3", "V1"),
    new("U3", "V3")
]);

var maximum = bipartite.Algorithms().Matching().HopcroftKarpMaximumBipartiteMatching(
    vertex => vertex.StartsWith("U", StringComparison.Ordinal));
```

Use an undirected graph for Eulerian and resilience analysis:

```csharp
using Net.Code.Graph;

var network = Graph.CreateUndirected<string>(
[
    new("A", "B"),
    new("B", "C"),
    new("C", "A"),
    new("C", "D"),
    new("D", "A")
]);

var eulerian = network.Algorithms().Structure().EulerianTraversal();
var resilience = network.Algorithms().Resilience().Connectivity();
```

Use ranking algorithms on relationship flow graphs:

```csharp
using Net.Code.Graph;

var influence = Graph.CreateDirected<string>(
[
    new("Landing", "Signup"),
    new("Landing", "Docs"),
    new("Docs", "Signup"),
    new("Signup", "Checkout"),
    new("Docs", "Checkout")
]);

var pageRank = influence.Algorithms().Ranking().PageRank();
var centrality = influence.Algorithms().Ranking().CentralityMetrics();
```

Roadmap emphasis is now on richer witnesses, stronger variants, and explicit contracts for hard classes such as Hamiltonian and full isomorphism workflows. Track these in `docs/POST_MVP_PLAN.md` and `docs/IMPLEMENTATION_CHECKLIST.json`.

## Solve the Question

Use this decision flow when prioritizing advanced analytics:

1. Start from the business outcome: global routing quality, assignment optimality, resilience threshold, or influence ranking.
2. Choose the simplest algorithm family that still provides the required contract.
3. Validate output on representative sparse and dense graphs before standardizing.

Use CLI for fast operational checks:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run pagerank --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run centrality --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run resilience --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run maximal-matching --input docs/graph-theory/dot/matching-bipartite.dot --json
```

For advanced scenarios such as Floyd-Warshall/Johnson, Hopcroft-Karp maximum matching, and Eulerian traversal, use the core library APIs shown above.

## Practice

1. Pick one dense graph and one sparse graph from your domain, then justify Floyd-Warshall versus Johnson and validate both on the same data.
2. Compare greedy maximal matching with Hopcroft-Karp maximum matching on one bipartite workload and quantify the difference in cardinality.
3. Run Eulerian traversal and resilience metrics on one operational network and explain how each output informs a different decision.

Previous: [Cut Vertices, Bridges, and Matching](10-cut-vertices-bridges-and-matchings.md)  
Back to overview: [Graph Theory Introduction](README.md)

