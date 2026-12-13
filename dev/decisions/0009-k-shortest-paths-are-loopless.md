# ADR 0009: k shortest paths are loopless and found with Yen's algorithm

## Context

QuikGraph ranks shortest paths with the Hoffman-Pavley algorithm, which may return walks that visit a vertex more than once: on a graph with a cycle, the second-best "path" can be the best one with a detour around the cycle. Callers who ask for alternative routes almost always want routes that a traveller could take without passing the same place twice. Paths of equal cost also need a fixed order, so that results are repeatable.

## Decision

`KShortestPaths` returns loopless (simple) paths only, computed with Yen's algorithm on the id-indexed core. Each spur search is a Dijkstra search with masked vertices and edges, not a search on a copied graph. Paths are identified by their edge sequence, so parallel edges give distinct paths. Among candidates of equal cost, the one found first is accepted first; the first path is the one `ShortestPath` returns. The method takes a `CancellationToken`, checked before every spur search, as decided in ADR 0008.

`BidirectionalShortestPath` returns a path of the same cost as `ShortestPath`, but may choose a different path among equally cheap ones, because the two searches discover vertices in a different order. QuikGraph has no bidirectional Dijkstra.

## Consequences

Code ported from QuikGraph's ranked shortest paths gets no paths with repeated vertices, and may therefore get fewer than `k` paths on graphs with cycles. Callers that need walks with cycles have no replacement. A randomized differential test checks Yen's costs against a brute-force enumeration of all simple paths, and bidirectional costs against `ShortestPath`.
