# Advanced Concepts and Algorithm Roadmap

## Real-Life Question

With baseline analytics already live, which next capability should be funded first for the highest business return: better routing, stronger risk analysis, influence ranking, or structural deduplication?

## Concept

Advanced graph theory extends the baseline toolkit into algorithm families with different feasibility profiles. Eulerian problems are often tractable under degree constraints, while Hamiltonian problems are generally hard and require constrained contracts. Connectivity can be quantified beyond components with edge and vertex connectivity metrics. Coloring supports conflict-aware allocation. Isomorphism supports structural deduplication but benefits from staged invariant-first workflows before full matcher APIs.

All-pairs shortest paths expand single-source routing into full distance maps, with Floyd-Warshall preferred for dense graphs and Johnson preferred for sparse graphs with possible negative edges but no negative cycles. Ranking metrics such as PageRank and centrality families convert topology into influence scores and should be exposed with explicit convergence and normalization semantics.

## Model It with `Net.Code.Graph`

The library already exposes many post-MVP baselines, including articulation points, bridges, Eulerian analysis, greedy maximal and Hopcroft-Karp matching, Prim/Kruskal minimum spanning forest, Floyd-Warshall and Johnson all-pairs shortest paths, deterministic greedy coloring, edge and vertex connectivity, PageRank, and closeness/betweenness centrality.

Roadmap emphasis is now on richer witnesses, stronger variants, and explicit contracts for hard classes such as Hamiltonian and full isomorphism workflows. Track these in `docs/POST_MVP_PLAN.md` and `docs/IMPLEMENTATION_CHECKLIST.json`.

## Solve the Question

Use this decision flow for prioritization:

1. Start from the business question: route coverage, resilience threshold, ranking, or structural equivalence.
2. Choose the lowest-complexity algorithm family that provides a correct contract for that question.
3. Validate on representative sparse and dense graphs before committing to API expansion.
4. Add unsupported but valuable concepts to the roadmap immediately if introduced in docs.

Use CLI for fast scenario checks while prioritizing:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run pagerank --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run centrality --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run resilience --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
```

## Practice

1. Pick one dense graph and one sparse graph from your domain and justify Floyd-Warshall versus Johnson.
2. Compare maximal and maximum matching guarantees for one bipartite workload.
3. Identify one production graph where articulation points already signal risk and describe what edge/vertex connectivity adds.

Previous: [Cut Vertices, Bridges, and Matching](10-cut-vertices-bridges-and-matchings.md)  
Back to overview: [Graph Theory Introduction](README.md)
