# Structure Analysis Behavior

This document defines current behavior for structural analysis algorithms on directed graphs.

## Supported Algorithms

- Topological sort
- Weakly connected components
- Strongly connected components

## Topological Sort Contract

- `TopologicalSort()` returns `TopologicalSortResult<TVertex>`.
- For DAGs:
  - `HasCycle` is `false`.
  - `Order` contains every vertex exactly once.
- For graphs with cycles:
  - `HasCycle` is `true`.
  - `Order` contains only the acyclic prefix resolved by Kahn processing.
  - `CycleVertices` contains vertices that still had unresolved incoming dependencies.

## Connected Components Contract

- Weak components treat every directed edge as bidirectional.
- Strong components use strong reachability (Kosaraju).
- Both methods return `ConnectedComponentsResult<TVertex>` with:
  - `Components`
  - `ComponentCount`
  - `TryGetComponentIndex(vertex, out index)`
  - `GetComponentIndex(vertex)`

## Deterministic Ordering

- Component discovery starts from the graph vertex enumeration order.
- In `DirectedAdjacencyGraph`, this corresponds to insertion order.
- Neighbor traversal order follows edge insertion order.
