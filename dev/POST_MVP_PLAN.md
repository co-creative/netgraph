# Post-MVP Plan

## Purpose
Define the implementation roadmap after MVP completion (`P0`-`P9`) for `Net.Code.Graph`.

This plan extends:
- `dev/IMPLEMENTATION_PLAN.md` (MVP roadmap)
- `dev/IMPLEMENTATION_CHECKLIST.json` (execution tracking)
- `AGENTS.md` (working constraints and phase workflow)

## Planning Principles
1. Keep pragmatic TDD for all feature work (`red -> green -> refactor`).
2. Preserve deterministic behavior, especially for algorithm tie handling.
3. Keep parity with QuikGraph where behavior is valuable; document intentional divergence with ADRs.
4. Preserve support for value and reference types (`struct`, `record struct`, and class) in all new APIs and algorithms.
5. Keep each phase independently shippable with docs, tests, and benchmark evidence where relevant.

## Post-MVP Phase Sequence

## Phase 10: Post-MVP Planning and Backlog Curation
### Goals
1. Freeze post-MVP scope and priorities.
2. Translate broad goals into trackable execution slices.

### Deliverables
1. This document.
2. Post-MVP phases and items in `dev/IMPLEMENTATION_CHECKLIST.json`.
3. Updated operating instructions in `AGENTS.md`.

### Exit Criteria
1. Backlog is phase-structured and testable.
2. Dependencies and sequencing are explicit.

## Phase 11: QuikGraph Parity and Contract Expansion
### Goals
1. Expand behavior parity coverage from high-value QuikGraph contracts.
2. Identify and codify intentional behavior differences.

### Deliverables
1. Parity matrix document (`dev/PARITY_MATRIX.md`).
2. Ported contract tests grouped by behavior category.
3. ADRs for intentional divergences.

### Exit Criteria
1. Parity matrix has no unknowns for targeted categories.
2. All targeted parity tests pass in CI.

## Phase 12: Performance and Scalability Program
### Goals
1. Baseline performance and allocations for core algorithms.
2. Prevent regressions with benchmark-driven guardrails.

### Deliverables
1. Benchmark project (`BenchmarkDotNet`) and representative graph fixtures.
2. Performance baseline reports for traversal and shortest-path algorithms.
3. Targeted optimizations with complexity and memory notes.

### Exit Criteria
1. Benchmark suite runs reproducibly.
2. Hot-path regressions are detectable with documented thresholds.

## Phase 13: API and Algorithm Expansion
### Goals
1. Add high-value algorithms beyond MVP.
2. Keep API discoverability and consistency intact.

### Candidate Deliverables
1. Maximum flow / minimum cut algorithms.
2. Additional shortest path variants (for example all-pairs or DAG-specialized).
3. Additional structural algorithms prioritized from parity backlog.
4. Ergonomic facade growth with explicit result types.

### Exit Criteria
1. New APIs include XML docs and usage examples.
2. Success/failure/edge cases are covered in tests for struct and class models.

## Phase 14: Interop and Package Ecosystem
### Goals
1. Extend interoperability beyond MVP GraphML subset.
2. Introduce optional ecosystem packages without polluting the core library.

### Candidate Deliverables
1. GraphML feature expansion (attributes/data keys/schema coverage).
2. Optional package for rendering/export (Graphviz-first).
3. Optional package for visualization interop (MSAGL bridge) after demand validation.

### Exit Criteria
1. Interop contracts are documented with supported/unsupported features.
2. Round-trip and failure-path tests cover each supported format/package.

## Phase 15: Release Automation and Adoption
### Goals
1. Move from internal quality to repeatable release operations.
2. Improve onboarding and adoption confidence.

### Deliverables
1. Automated package publishing pipeline with signed artifacts policy.
2. Versioning/changelog workflow and release checklist hardening.
3. Extended cookbook docs and migration guidance.

### Exit Criteria
1. Dry-run release is reproducible from CI.
2. Public release checklist is complete and verifiable.

## Phase 16: `graph` Console Tool (GraphML Visualization and Conversion)
### Goals
1. Provide a first-party `dotnet` CLI tool named `graph` for GraphML-centric workflows.
2. Make Graph visualization and format conversion reproducible without writing custom code.

### Deliverables
1. New console/tool project (`src/Net.Code.Graph.Tool`) with command root `graph`.
2. Command set for:
   - Rendering GraphML to visual artifacts (`svg`, `png`) through Graphviz.
   - Converting GraphML and DOT representations.
   - Inspecting graph metadata and structure counts.
   - Running algorithm scenarios on input graphs (starting with `shortest-path`).
3. User docs for install/use, including local tool manifest and `dotnet tool` packaging guidance.

### Exit Criteria
1. `graph` tool commands are covered by automated tests and stable exit codes.
2. End-to-end examples are documented and validated in CI.

## Phase 17: Graph Theory Coverage in Core API
### Goals
1. Promote high-value graph-theory concepts from CLI-only workflows into first-class core APIs.
2. Keep CLI and library capabilities aligned so tutorial concepts are available both programmatically and from the tool.

### Candidate Deliverables
1. Core algorithms for articulation points (cut vertices) and bridges.
2. Core matching APIs (at minimum greedy maximal matching, followed by maximum matching where feasible).
3. Graph measurement APIs (degree utilities, eccentricity, radius, diameter) with deterministic result contracts.
4. Facade integration and XML docs for all new algorithms.

### Exit Criteria
1. New algorithms are available in `Net.Code.Graph` facades with tests for class/struct parity.
2. Tutorial workflows no longer rely on CLI-only implementations for these concepts.
3. Roadmap and docs clearly state any remaining concept gaps.

## Phase 18: Advanced Theory Algorithms and Analytics
### Goals
1. Expand the core algorithm portfolio with high-value topics from broader graph-theory curricula.
2. Add all-pairs, connectivity resilience, and ranking capabilities with deterministic contracts.

### Candidate Deliverables
1. Prim minimum spanning tree API (complementing existing Kruskal support).
2. All-pairs shortest paths:
   - Floyd-Warshall for dense/dynamic-programming style workloads.
   - Johnson for sparse weighted workloads with negative-edge support constraints.
3. Bipartite maximum matching via Hopcroft-Karp, alongside existing greedy maximal matching.
4. Traversability-focused algorithms:
   - Eulerian path/circuit detection and construction.
   - Feasibility analysis hooks for Hamiltonian scenarios (with explicit non-polynomial caveats).
5. Connectivity resilience metrics (edge connectivity / vertex connectivity baselines).
6. Graph analytics metrics:
   - PageRank.
   - Centrality measures (starting with closeness and betweenness).
7. Graph coloring baseline (deterministic greedy coloring) with explicit non-optimality contract.

### Exit Criteria
1. Each new algorithm family has explicit complexity and precondition documentation.
2. APIs expose structured result types and deterministic ordering where applicable.
3. Struct/class parity tests cover all newly added public APIs.
4. Tutorial chapters include concept explanations and runnable examples for implemented slices.

## Phase 19: Performance and Ergonomics Core
### Goals
Make `Net.Code.Graph` measurably faster than QuikGraph on common workloads while keeping the API scenario-first, following `PERFORMANCE_BRIEF.md`.

### Deliverables
1. BenchmarkDotNet suite against QuikGraph with a recorded baseline (done).
2. Id-indexed storage, cached compressed-sparse-row topology and graph-owned vertex identity (done).
3. Traversal, shortest paths and directed structure analysis on the new core, with generic costs and differential tests against the old implementation (done).
4. Implicit search over neighbour functions (done).
5. Port the remaining families (spanning trees, flow, undirected structure, measurements, ranking, coloring, matching, resilience), aligning their parameter names (`weight`) and generic costs with shortest paths.
6. Vertex and edge removal (done).

### Exit Criteria
Every family runs on the core, differential tests pass, and `PERFORMANCE.md` shows no workload slower than QuikGraph.

## Phase 20: Interactive Visualization
### Goals
One command turns any supported graph file into an interactive, animated view that runs offline in a browser, with algorithm results computed by the library shown as overlays.

### Deliverables
1. `graph view <file>` writes one self-contained HTML file and opens it.
2. Overlays for traversal order, shortest paths, components, ranking and structure.
3. A library entry point so applications can produce the same view.

### Exit Criteria
The view opens without network access, has no console errors on the sample graphs, escapes user-provided labels, and is covered by tests.

## Phase 21: Core Model and Breadth
### Goals
Close the gaps that a survey of graph libraries in other languages (`LIBRARY_LANDSCAPE.md`) shows against the integer-core libraries (igraph, rustworkx, NetworKit) and the breadth-first libraries (NetworkX), without giving up the typed API or the measured performance.

### Deliverables
1. Incoming edges on directed graphs, served from a lazily built transposed topology (done).
2. Zero-copy views (subgraph by vertex or edge predicate, reversed, undirected projection) passed to the core as masks (done).
3. `CancellationToken` overloads for long-running algorithms, and parallel all-pairs shortest paths, betweenness, closeness and PageRank above a measured size threshold.
4. Graph generators (path, cycle, complete, grid, random G(n, p), Barabási-Albert, Watts-Strogatz) with deterministic seeds (done).
5. DOT and GML readers and writers in the library, shared with the `graph` tool (done).
6. Community detection (Louvain, then Leiden), k shortest paths (Yen) and bidirectional Dijkstra, then subgraph isomorphism (VF2) (done).
7. A cross-library benchmark against rustworkx, igraph and NetworKit on SNAP and GAP Benchmark Suite graphs.

### Exit Criteria
Each deliverable ships with differential or property tests and documentation, and every speed claim is backed by a recorded benchmark.

## 1.0.0 Release
### Goals
Ship 1.0.0 with the open roadmap closed or honestly deferred, and the API conventions fixed (`dev/decisions/0008-conventions-for-1.0.md`).

### Deliverables
1. Phases 19 to 21 complete, or their remainder listed in plain language in `docs/ROADMAP.md`.
2. QuikGraph features without a counterpart (condensation, transitive closure and reduction, assignment, directed Eulerian trails, cliques, vertex cover, lowest common ancestor, random walks, incremental components) added where they fit the library.
3. `Net.Code.Graph.Msagl` published with a real MSAGL layout adapter.
4. Large graphs in `graph view`: live mode and a WebGL renderer.
5. Release gate: green CI and Pages on the release commit, local pack and tool install dry run, tag `v1.0.0`.

## Dependency Notes
1. Phase 11 should start immediately after Phase 10.
2. Phase 12 should begin as soon as parity baselines for core algorithms are stable.
3. Phase 13 priorities should be selected from parity gaps and user-demand signals.
4. Phase 14 can run partly in parallel with Phase 13 using separate package boundaries.
5. Phase 15 should harden during late Phase 13/14 and finalize before first non-preview release.
6. Phase 16 can begin in parallel with late Phase 15 documentation/adoption work.
7. Phase 17 should prioritize concepts currently demonstrated in docs via CLI-only implementations.
8. Phase 18 should follow Phase 17 and prioritize algorithms with clear educational and production demand overlap.
9. Phase 21 starts after vertex and edge removal (Phase 19, deliverable 6), because views and incoming edges build on the same storage changes.

## Phase Gate Checklist (applies to every post-MVP phase)
1. Tests added first where feasible; rationale documented when not feasible.
2. `dotnet build` passes.
3. `dotnet test` passes.
4. Docs updated for user-facing behavior.
5. Commit completed phase.
