# ADR 0001: Initial QuikGraph Parity Divergences

## Context
Phase `P11` expands behavior parity coverage against selected QuikGraph traversal and shortest-path contracts.

Some QuikGraph behaviors are tied to an event-driven algorithm object model (`InitializeVertex`, `DiscoverVertex`, `VerticesColors`, mutable rooted algorithm state) that does not match the intended API style of `Net.Code.Graph`.

`Net.Code.Graph` prioritizes:
- scenario-first entry points,
- explicit result objects,
- deterministic, allocation-aware defaults.

## Decision
Keep the following intentional divergences while preserving core algorithm correctness:

1. Traversal API remains rooted and result-oriented (`BreadthFirst`, `DepthFirst`) without exposing color/event hooks.
2. No `ProcessAllComponents` traversal mode in the current public API; traversal covers the component reachable from the provided start vertex.
3. `ShortestPathResult<TVertex>.Distances` keeps reached vertices only; unreachable vertices are represented through `GetDistance(vertex) == double.PositiveInfinity` and `TryGetPath == false`. (Superseded by ADR 0003: `DistanceTo` now returns `null`.)

## Consequences
Benefits:
- Smaller, more discoverable API for common workflows.
- Less surface area tied to mutable algorithm internals.
- Lower default memory overhead for shortest-path result storage.

Constraints:
- Direct one-to-one port of some QuikGraph algorithm contract tests is not possible without adaptation.
- Advanced observer-style integrations require future extensibility APIs if needed.

Follow-up:
- Track these divergences in `docs/PARITY_MATRIX.md`.
- Revisit component-wide traversal and full-distance materialization if user demand justifies additive APIs.
