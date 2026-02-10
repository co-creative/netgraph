# Phase 13 Algorithm Prioritization

## Purpose
Capture the selection rationale for the first `P13` algorithm slices.

## Inputs Considered
1. QuikGraph parity references:
   - `tests/QuikGraph.Tests/Algorithms/MaximumFlow/EdmondsKarpMaximumFlowAlgorithmTests.cs`
   - `tests/QuikGraph.Tests/Algorithms/ShortestPath/DagShortestPathAlgorithmTests.cs`
2. Existing `Net.Code.Graph` roadmap and parity matrix:
   - `docs/POST_MVP_PLAN.md`
   - `docs/PARITY_MATRIX.md`
3. API ergonomics goals:
   - scenario-first entry points
   - explicit result objects
   - deterministic behavior

## Selected First Slices
1. Maximum flow / minimum cut:
   - Algorithm: Edmonds-Karp.
   - Rationale: high practical value, deterministic, direct parity anchor in QuikGraph.
   - Result shape: explicit `MaxFlowResult<TVertex, TEdge>` with max-flow value, per-edge flows, and min-cut partition/edges.

2. Additional shortest-path variant:
   - Algorithm: DAG single-source shortest paths.
   - Rationale: complements Dijkstra/A*/Bellman-Ford and maps directly to QuikGraph DAG shortest-path support.
   - Result shape: reuse existing `ShortestPathResult<TVertex>`.

## Deferred Candidates (later in P13+)
1. Additional flow strategies (Push-Relabel, Dinic).
2. All-pairs shortest paths (Floyd-Warshall / Johnson).
3. k-shortest paths and ranked path variants.

## Acceptance for This Prioritization
1. Both selected slices implemented with facade exposure.
2. Both slices validated with struct/class parity tests.
3. Docs updated with runnable examples.
