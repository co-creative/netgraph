# ADR 0010: Condensation and transitive graphs

## Context

QuikGraph offers `CondensateStronglyConnected`, `CondensateWeaklyConnected`, `ComputeTransitiveClosure` and `ComputeTransitiveReduction`. Its condensation returns a graph whose vertices are graphs; both transitive algorithms walk the vertices in topological order and throw `NonAcyclicGraphException` on any cycle, and the closure needs an edge factory. Net.Code.Graph needs the same capabilities with result objects, deterministic order and any vertex type.

## Decision

`Condensation()` returns a `CondensationResult<TVertex, TEdge>`: the strongly connected components with the same order and indexes as `StronglyConnectedComponents()`, a component lookup, and a read-only directed graph whose vertices are the component indexes and whose `CondensedEdge<TEdge>` edges carry the original edges between two components in insertion order. Integer component vertices work for every vertex type and make the topological order visible: every condensed edge runs from a lower to a higher index. Edges inside a component are left out. There is no weak condensation: no edge runs between two weakly connected components, so it would be `WeaklyConnectedComponents()` with an empty graph. QuikGraph's edge-merge condensation, which removes vertices that fail a predicate and joins their neighbors, is a different operation and is not part of this decision.

`TransitiveClosure()` accepts any directed graph, cycles included, and differs from QuikGraph there. It works on the condensation, so a cycle costs nothing extra, and it follows the usual definition with paths of at least one edge: a vertex on a cycle, a self-loop included, gets a self-loop. The overload without a factory returns `Edge<TVertex>` values; the overload with a factory reuses the first original edge between two vertices and calls the factory only for pairs without one. The closure holds one edge per reachable pair, so parallel edges are merged.

`TransitiveReduction()` keeps QuikGraph's restriction to acyclic graphs and throws `InvalidOperationException`, as `DagShortestPaths` does. On a graph with a cycle the smallest subgraph with the same reachability is not unique, and finding one of minimum size is NP-hard; the reduction of the condensed graph is the unique, cheap alternative, and the documentation shows it. Of parallel edges only the first is kept, and kept edges stay in insertion order.

Both transitive algorithms return a new `DirectedAdjacencyGraph` with every vertex of the input in insertion order and the input's vertex comparer, and take a `CancellationToken` because they cost more than linear time.

## Consequences

Code that relied on QuikGraph throwing for a cyclic closure gets self-loops instead. The closure and the reduction keep one bit per pair of components or vertices, O(V² / 8) bytes, which limits them to graphs of some tens of thousands of vertices; the documentation states it.
