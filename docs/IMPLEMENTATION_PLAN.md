# Implementation Plan

## Purpose
This is the end-to-end implementation plan for `Net.Code.Graph`, a modern .NET graph library inspired by QuikGraph behavior.

This plan is aligned with:
- `AGENTS.md`
- `docs/ARCHITECTURE.md`
- `D:\dev\jhgbrt\QuikGraph\SUMMARY.md`

Post-MVP roadmap is maintained in `docs/POST_MVP_PLAN.md`.

## Delivery Principles
1. Work in pragmatic TDD slices: red -> green -> refactor.
2. Prefer small vertical increments over large horizontal rewrites.
3. Keep API ergonomics as a first-class constraint.
4. Use QuikGraph as a behavior oracle, not an architectural template.
5. Stabilize public contracts before expanding feature breadth.

## MVP Scope
1. Core abstractions and graph structures.
2. Construction and facade APIs.
3. Traversal algorithms: BFS, DFS.
4. Shortest path algorithms: Dijkstra, A*, Bellman-Ford.
5. Topological sort and connected components.
6. Minimum spanning tree (Kruskal and/or Prim).
7. GraphML serialization baseline.
8. CI, documentation, and API governance.

## Out of Scope (MVP)
1. QuikGraph compatibility shim.
2. Legacy target frameworks.
3. Graphviz/MSAGL/Petri packages.
4. Broad optimization work before correctness and API shape stabilize.

## Phased Roadmap

## Phase 0: Foundation and Repository Hygiene
### Goals
1. Prepare project structure for incremental feature work.
2. Remove placeholders and establish conventions.

### Deliverables
1. Folder layout from `docs/ARCHITECTURE.md`.
2. Replacement of placeholder types in `src/Net.Code.Graph`.
3. Test folder segmentation in `src/Net.Code.Graph.UnitTests`.
4. Initial decision log folder: `docs/decisions/`.

### Acceptance Criteria
1. Build succeeds.
2. Test project runs successfully.
3. Structure matches architecture document.

## Phase 1: Core Abstractions and Basic Structures
### Goals
1. Define minimal but stable graph contracts.
2. Implement directed and undirected adjacency structures.

### Deliverables
1. `IEdge<TVertex>` and base edge implementation.
2. Read-only and mutable graph interfaces for directed and undirected graphs.
3. Directed adjacency graph implementation.
4. Undirected graph implementation.
5. Comparer-aware constructors/options.

### TDD Slice Sequence
1. Add vertex and edge mutation/query tests.
2. Implement minimal mutation/query behavior.
3. Add adjacency and invariant tests (counts, symmetry for undirected).
4. Refactor internals while preserving tests.

### Acceptance Criteria
1. Structures pass correctness and invariants tests.
2. Null and invalid argument behavior is explicit and tested.
3. Complexity claims for core operations are documented.

## Phase 2: Facade and Construction APIs
### Goals
1. Provide discoverable entry points for common workflows.
2. Avoid exposing internal complexity to first-time users.

### Deliverables
1. `Graph.CreateDirected<TVertex>()`.
2. `Graph.CreateUndirected<TVertex>()`.
3. `Graph.FromEdges(...)` overloads.
4. Initial algorithm access facade (`graph.Algorithms()` scaffold).

### TDD Slice Sequence
1. Add ergonomics tests for graph creation and common setup flows.
2. Implement simple overloads first.
3. Add options/comparer overloads.
4. Refactor naming/API shape with tests as guardrails.

### Acceptance Criteria
1. “Time to first graph” examples are trivial and tested.
2. Public API naming is consistent and typo-free.

## Phase 3: Traversal Algorithms (BFS, DFS)
### Goals
1. Deliver reliable traversal primitives with clean result shapes.
2. Ensure deterministic traversal order when configured.

### Deliverables
1. BFS implementation with traversal result object.
2. DFS implementation with traversal result object.
3. Optional configuration via options object (where needed).

### TDD Slice Sequence
1. Add traversal correctness tests on small canonical graphs.
2. Add edge-case tests (disconnected graphs, single node, cycles).
3. Implement BFS minimal path.
4. Implement DFS minimal path.
5. Add determinism tests with fixed insertion/order rules.

### Acceptance Criteria
1. Traversal correctness on representative graph families.
2. Documented behavior for disconnected components and start-vertex constraints.

## Phase 4: Shortest Path (Dijkstra, A*)
### Goals
1. Provide practical shortest-path APIs with explicit results.
2. Keep weight handling predictable and testable.

### Deliverables
1. Dijkstra with weight selector/options.
2. A* with heuristic selector/options.
3. Path reconstruction and cost reporting result objects.

### TDD Slice Sequence
1. Add Dijkstra tests on weighted graphs with known answers.
2. Add tests for unreachable vertices and tie situations.
3. Implement Dijkstra core.
4. Add A* tests (admissible heuristic and zero-heuristic equivalence to Dijkstra).
5. Implement A*.

### Acceptance Criteria
1. Correct path and distance outputs.
2. Clear behavior when no path exists.
3. Deterministic tie behavior documented and tested.

## Phase 5: Bellman-Ford
### Goals
1. Support graphs with negative weights.
2. Detect and report negative cycles.

### Deliverables
1. Bellman-Ford algorithm and result model.
2. Negative cycle detection surface.

### TDD Slice Sequence
1. Add baseline shortest-path tests with negative weights.
2. Add negative-cycle detection tests.
3. Implement relax/update iterations.
4. Implement cycle detection and reporting.

### Acceptance Criteria
1. Correct results with and without negative edges.
2. Explicit, tested behavior for negative cycles.

## Phase 6: Topological Sort and Connected Components
### Goals
1. Deliver foundational structural analyses.
2. Keep error/precondition behavior explicit.

### Deliverables
1. Topological sort for DAGs.
2. Weak connected components.
3. Strongly connected components.

### TDD Slice Sequence
1. Add DAG and cyclic graph tests for topological sort.
2. Implement topological sort with cycle reporting policy.
3. Add component tests on disconnected and mixed graphs.
4. Implement weak and strong component algorithms.

### Acceptance Criteria
1. Topological order validity is test-verified.
2. Component outputs are stable and correctly partition vertices.

## Phase 7: Minimum Spanning Tree (Kruskal and/or Prim)
### Goals
1. Provide MST support for undirected weighted graphs.
2. Maintain predictable behavior and reporting.

### Deliverables
1. Kruskal and/or Prim implementation.
2. MST result object with selected edges and total weight.

### TDD Slice Sequence
1. Add known MST fixture tests.
2. Add disconnected graph and tie behavior tests.
3. Implement selected MST algorithm.
4. Add second algorithm if needed for completeness.

### Acceptance Criteria
1. Correct total weight and edge set size for connected graphs.
2. Clear behavior for disconnected inputs (forest semantics or explicit failure).

## Phase 8: GraphML Serialization
### Goals
1. Provide baseline import/export for interoperability.
2. Keep serialization contracts explicit and safe.

### Deliverables
1. GraphML writer for directed and undirected graphs.
2. GraphML reader for supported schema subset.
3. Round-trip tests.

### TDD Slice Sequence
1. Add write/read smoke tests.
2. Add round-trip tests for representative graphs.
3. Add malformed input and unsupported-feature tests.
4. Implement parser and writer incrementally.

### Acceptance Criteria
1. Round-trip preserves structure and labels covered by MVP model.
2. Malformed input handling is deterministic and tested.

## Phase 9: Hardening and Release Readiness
### Goals
1. Make quality bar and development workflow reliable.
2. Finalize docs and release mechanics.

### Deliverables
1. CI workflow for build and tests.
2. Analyzer and formatting enforcement.
3. API compatibility checks (or baseline snapshot approach).
4. Quickstart guides and algorithm usage docs.

### Acceptance Criteria
1. CI passes on all pushes and pull requests.
2. Public API changes are intentional and reviewable.
3. Docs include runnable examples for core scenarios.

## Cross-Cutting Workstreams
## API Governance
1. Keep naming and discoverability stable.
2. Record intentional breaking changes in decision logs.

## Performance
1. Defer deep tuning until correctness is stable.
2. Add benchmarks for core algorithms after Phase 4.

## Behavior Parity
1. Port high-value QuikGraph test scenarios by behavior category.
2. Track parity gaps explicitly in a backlog.

## Documentation
1. Keep docs updated with every major feature slice.
2. Prefer task-focused examples over reference-only text.

## Risk Register
1. Risk: API over-design early.
Mitigation: enforce small TDD slices and favor concrete scenarios.
2. Risk: behavior drift from QuikGraph edge cases.
Mitigation: parity-oriented contract tests.
3. Risk: performance regressions as features grow.
Mitigation: benchmark gates for hot algorithms.
4. Risk: scope creep beyond MVP.
Mitigation: strict phase exit criteria and deferred integrations.

## Completion Definition (MVP)
1. All MVP phases completed with passing tests.
2. Core docs and quickstarts published in `docs/`.
3. CI and quality checks stable.
4. Known limitations documented with explicit follow-up backlog.
