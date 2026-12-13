# ADR 0012: Algorithms that close the remaining QuikGraph gaps

## Context

QuikGraph has a number of algorithms that Net.Code.Graph lacked: the Hungarian assignment, directed Eulerian trails, cliques, an approximate vertex cover, offline lowest common ancestors, random walks, incremental connected components, a traveling salesman search and Kernighan–Lin partitioning. Several of them are shaped by QuikGraph's algorithm-object design, with events, edge chains and graph observers, which ADR 0008 rules out. This record lists where the new methods behave differently. Condensation and the transitive graphs are covered by ADR 0010.

## Decision

`Assignment.Hungarian(costs)` takes a rectangular matrix of any `INumber<T>` cost type, not only `int`, transposes when there are more rows than columns, and computes the total with checked arithmetic. It uses potentials (Jonker–Volgenant style) in O(n²·m) instead of QuikGraph's step-by-step iterations, and exposes no iteration history. A graph-based overload for weighted bipartite graphs is not part of this decision.

`EulerianTraversal()` on a directed graph returns the same result type as on an undirected graph, with one trail when there is one. QuikGraph's `EulerianTrailAlgorithm` can also cover a graph without an Eulerian trail with several trails by adding temporary edges; that is not offered.

`MaximalCliques()` enumerates lazily with Bron–Kerbosch and a Tomita pivot; QuikGraph only has an abstract `MaximumCliqueAlgorithmBase`. `ApproximateMinimumVertexCover()` takes the endpoints of a maximal matching built by taking the edges in insertion order, where QuikGraph picks edges at random; the result is deterministic and keeps the factor-2 guarantee.

`RandomWalk` offers uniform and weight-proportional steps with an optional seed. QuikGraph's edge chains (round robin, normalized and vanishing Markov chains, marked edges) and its cycle-popping random spanning tree are not offered; a walk stops at a vertex with no edge to take instead of raising an event.

`IncrementalConnectedComponents<TVertex>` is a standalone union-find structure that can start from a graph. QuikGraph's version subscribes to the graph's edge-added events; Net.Code.Graph graphs raise no events, and a structure that does not watch the graph cannot be invalidated by a removal, which union-find cannot handle. The method to test connectivity is named `AreConnected`.

`LowestCommonAncestors(root, pairs)` works on directed and undirected trees and throws `InvalidOperationException` when the part reached from the root is not a tree, where QuikGraph assumes a tree. Pairs whose vertices are not below the root have no answer.

`ApproximateTravelingSalesmanTour` is a heuristic: a nearest-neighbor tour improved by 2-opt over shortest-path distances, so the graph need not be complete. QuikGraph's `TSP` is an exact branch-and-bound search with no time limit; an exact search waits for the time-limit contract that the roadmap describes for hard problems.

`KernighanLinBisection` runs passes until one does not lower the cut, instead of a fixed number of iterations, starts from insertion order or a seeded random split, and keeps a pass only when the recomputed cut is strictly lower, so rounding cannot make it cycle.

## Consequences

Every gap that fits the conventions of ADR 0008 is closed with a result object, deterministic output and, where the cost is more than linear, a cancellation token. The features listed as missing on the migration page remain open: an exact traveling salesman search, weak and edge-merge condensation, multi-trail Euler covers, Markov edge chains and random spanning trees, flow augmentors and balancing, and the Data and Petri packages.
