# Decisions

This folder stores the architecture decision records (ADRs) made up to 1.0.0. It is frozen history: new decisions are recorded in OpenSpec changes (`openspec/changes/<name>/design.md`, see `AGENTS.md`), and these records are kept so existing links keep working.

Use one file per decision with a sortable name (`NNNN-short-title.md`). Recorded decisions:
- [0001: Initial QuikGraph parity divergences](0001-initial-quikgraph-parity-divergences.md)
- [0002: MSAGL bridge package boundary](0002-msagl-bridge-package-boundary.md) (superseded by 0011)
- [0003: Id-indexed core and generic costs](0003-id-indexed-core-and-generic-costs.md)
- [0004: Visualization as a self-contained static page](0004-visualization-as-a-static-page.md)
- [0005: Vertex and edge removal](0005-vertex-and-edge-removal.md)
- [0006: Graph types in the root namespace](0006-graph-types-in-the-root-namespace.md)
- [0007: Infinite eccentricity when a vertex is unreachable](0007-infinite-eccentricity-when-a-vertex-is-unreachable.md)
- [0008: API conventions fixed for 1.0](0008-conventions-for-1.0.md)
- [0009: k shortest paths with Yen](0009-k-shortest-paths-with-yen.md)
- [0010: Condensation and transitive graphs](0010-condensation-and-transitive-graphs.md)
- [0011: MSAGL layout package](0011-msagl-layout-package.md)
- [0012: Algorithms that close the remaining QuikGraph gaps](0012-quikgraph-gap-algorithms.md)
- [0013: Live graph view, opt-in next to the static page](0013-live-graph-view.md)

Suggested template:

```md
# ADR XXXX: Title

## Context
What problem or tradeoff is being addressed?

## Decision
What was chosen?

## Consequences
What are the expected benefits, constraints, and follow-up impacts?
```
