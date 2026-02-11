# Structure Analysis Behavior

This document defines current behavior for structural analysis algorithms on directed graphs.

## Supported Algorithms

The structure-analysis surface supports topological sort, weakly connected components, and strongly connected components.

## Topological Sort Contract

`TopologicalSort()` returns `TopologicalSortResult<TVertex>`. For DAGs, `HasCycle` is `false` and `Order` contains every vertex exactly once. For cyclic graphs, `HasCycle` is `true`, `Order` contains only the acyclic prefix resolved by Kahn processing, and `CycleVertices` contains vertices that still had unresolved incoming dependencies.

## Connected Components Contract

Weak components treat each directed edge as bidirectional, while strong components use strong reachability (Kosaraju). Both methods return `ConnectedComponentsResult<TVertex>` with `Components`, `ComponentCount`, `TryGetComponentIndex(vertex, out index)`, and `GetComponentIndex(vertex)`.

## Deterministic Ordering

Component discovery starts from graph vertex enumeration order; in `DirectedAdjacencyGraph`, this corresponds to insertion order. Neighbor traversal order also follows edge insertion order.

## See Also

- [Traversal](TRAVERSAL.md)
- [Minimum Spanning Trees](MINIMUM_SPANNING_TREES.md)
- [Graph Theory: Cut Vertices, Bridges, and Matching](graph-theory/10-cut-vertices-bridges-and-matchings.md)
