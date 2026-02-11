# Advanced Concepts and Algorithm Roadmap

This chapter extends the tutorial with advanced topics that often appear in graph-theory curricula and production graph systems. The goal is to explain the concepts clearly, connect them to algorithm families, and map each topic to current `Net.Code.Graph` support or roadmap backlog.

## Traversability: Eulerian and Hamiltonian Ideas

Traversal theory usually distinguishes between edge-focused and vertex-focused "visit exactly once" problems. An Eulerian path or circuit is about covering edges exactly once, while a Hamiltonian path or cycle is about visiting vertices exactly once. This distinction matters because the algorithmic difficulty is very different: Eulerian path construction can be done efficiently when degree constraints are satisfied, while Hamiltonian variants are generally hard and often require heuristics or constrained search in practical tooling.

In practical graph applications, Eulerian checks are useful for route stitching, stroke/path reconstruction, and certain sequencing tasks where edge coverage is primary. Hamiltonian-style requirements show up in routing and scheduling variants where vertex uniqueness is central. Tutorialspoint's traversability material is a good conceptual reference here; this project will track Eulerian support earlier than Hamiltonian support because the former has stronger deterministic algorithmic footing for a first-class library API.

## Connectivity Beyond Components

Connected components tell you whether groups are disconnected, but they do not quantify how fragile those connections are. Edge connectivity and vertex connectivity extend this idea by asking how many edges or vertices must fail before the graph disconnects. These metrics are core to resilience analysis in network design, dependency planning, and infrastructure risk modeling.

`Net.Code.Graph` currently supports weak/strong components and cut-vertex/bridge detection. Those are an important foundation because articulation points and bridges are effectively "connectivity equals one" signals for vertices and edges. The next step is general `k`-connectivity style metrics and APIs that quantify robustness, not just identify single failure points.

## Coloring, Planarity, and Graph Structure Constraints

Graph coloring assigns colors (labels) to vertices such that adjacent vertices differ. Coloring is central to scheduling, register allocation, conflict resolution, and partitioning problems. Exact minimum coloring is hard in general, so practical libraries usually start with deterministic greedy heuristics and then add stronger heuristics (for example DSATUR-like strategies) where value is proven.

Planarity asks whether a graph can be drawn without edge crossings. This matters in visualization, circuit design, and map-like layouts, where topological embedding quality affects readability and downstream decisions. Planarity testing is a specialized structural capability and should be added with careful API design, because users often need both a yes/no answer and an explanatory witness (embedding or obstruction).

## Isomorphism and Invariants

Graph isomorphism asks whether two graphs are structurally the same up to vertex relabeling. In practice, full isomorphism support is often paired with cheap invariants (degree sequence, component profile, edge/vertex counts) to avoid expensive checks when graphs are obviously different. Isomorphism-aware workflows are relevant for deduplication, pattern detection, and test fixture normalization.

This project should treat isomorphism as a staged roadmap topic: start with deterministic invariant utilities, then evaluate adding a full matcher API only after real usage pressure justifies maintenance cost.

## Feasibility Constraints: Hamiltonian and Full Isomorphism

Hamiltonian path and cycle problems are fundamentally harder than Eulerian checks in the general case. That difference is not just academic: it materially affects API contracts, performance predictability, and user expectations in production systems. A first-class Hamiltonian API that appears deterministic and "always practical" would be misleading for large or unconstrained inputs, because worst-case behavior can grow exponentially.

For `Net.Code.Graph`, the practical path is to treat Hamiltonian support as an explicitly constrained capability, not a default baseline algorithm. In concrete terms, this means any future Hamiltonian API should require one of three contract styles: bounded-size exact search, special-graph-class guarantees, or heuristic mode with explicit non-optimality and non-completeness caveats. The roadmap should avoid exposing an unconstrained "find Hamiltonian cycle" method without these guardrails.

Full graph isomorphism has similar product constraints even though modern algorithms and practical heuristics perform well on many real datasets. The key issue is contract clarity. A complete matcher API should only be added once the project is ready to maintain canonical labeling strategy choices, witness mappings, and fallback behavior. Until then, invariant utilities and staged matching pipelines provide better operational predictability than a monolithic black-box isomorphism call.

## All-Pairs Shortest Paths and Ranking Metrics

Single-source shortest path is already covered by Dijkstra, A*, Bellman-Ford, and DAG shortest paths. Many analytical workloads, however, need distances between all vertex pairs. Floyd-Warshall provides a dense-graph dynamic-programming baseline, while Johnson's algorithm is often better for sparse graphs with possible negative weights but no negative cycles.

Ranking metrics such as PageRank and centrality families (degree, closeness, betweenness, eigenvector) convert structural information into influence/importance scores. These are widely used in recommendation, search, network analytics, and graph observability. They should be introduced with explicit convergence and normalization contracts so users can reason about reproducibility and interpretation.

## Matching Roadmap: From Maximal to Maximum

The library currently provides greedy maximal matching for undirected graphs. This is useful as a fast baseline and educational tool, but it does not guarantee maximum cardinality. For bipartite graphs, Hopcroft-Karp is the canonical next algorithm because it offers strong complexity and deterministic behavior for a high-value class of real workloads.

Longer term, matching APIs should make scope explicit: maximal vs maximum, bipartite vs general, unweighted vs weighted. Clear naming and result contracts prevent conceptual confusion and keep user expectations aligned with algorithm guarantees.

## Practical Mapping to `Net.Code.Graph`

The currently implemented baseline now includes articulation points and bridges, Eulerian path/circuit analysis, greedy maximal matching and Hopcroft-Karp bipartite maximum matching, Prim and Kruskal minimum spanning forest variants, Floyd-Warshall and Johnson all-pairs shortest paths, deterministic greedy coloring, connectivity resilience baselines (edge/vertex connectivity), and ranking analytics (PageRank plus closeness/betweenness centrality).

The remaining roadmap emphasis is therefore no longer the first implementation of these families, but iterative quality improvements such as richer result witnesses, stronger algorithm variants (for example more advanced coloring heuristics), and explicit constrained APIs for hard classes such as Hamiltonian and full isomorphism workflows.

These roadmap items are tracked in `docs/POST_MVP_PLAN.md` and `docs/IMPLEMENTATION_CHECKLIST.json`.

## Practice

1. Pick one dense graph and one sparse graph from your domain, then explain which all-pairs algorithm family (Floyd-Warshall vs Johnson) is a better fit and why.
2. For a bipartite scenario, compare what a maximal matching guarantees versus what a maximum matching would guarantee.
3. Identify one graph in your system where articulation points already signal risk, then describe what additional insight edge/vertex connectivity metrics would add.

Previous: [Cut Vertices, Bridges, and Matching](10-cut-vertices-bridges-and-matchings.md)  
Back to overview: [Graph Theory Introduction](README.md)
