# ADR 0009: k shortest paths with Yen's algorithm on the id-indexed core

## Context

QuikGraph ranks shortest paths with the Hoffman-Pavley algorithm (`RankedShortestPathHoffmanPavley`). It enumerates deviation paths, drops those that repeat a vertex, and returns each path as a sequence of edges. It works on directed (bidirectional) graphs only, takes `double` weights, rejects a `maxCount` of 1 or less, and returns no path when the source is the target. The order of paths of equal cost is not specified.

## Decision

`KShortestPaths` uses Yen's algorithm, which produces loopless (simple) paths directly instead of filtering walks. It runs on the id-indexed core: each spur search is a Dijkstra search with masked vertices and edges (generation stamps), so no graph is copied. Paths are identified by their edge sequence, so parallel edges give distinct paths. It differs from QuikGraph in these points:

- It works on directed and undirected graphs, with any numeric cost type and checked arithmetic, and has an unweighted overload that counts edges.
- `k` must be positive; `k = 1` is valid and returns the shortest path.
- From a vertex to itself it returns the single path with no edges, as `ShortestPath` does.
- Each path is a `GraphPath` with vertices, edges and cost.
- Ties are deterministic: among candidates of equal cost, the one found first is accepted first, and the first path is the one `ShortestPath` returns.
- It takes a `CancellationToken`, checked before every spur search, following ADR 0008.

`BidirectionalShortestPath` returns a path of the same cost as `ShortestPath`, but may choose a different one among equally cheap paths, because the two searches discover vertices in a different order. QuikGraph has no bidirectional Dijkstra.

## Consequences

Code ported from `RankedShortestPathHoffmanPavley` gets the same set of costs, in a fixed order, with `GraphPath` objects instead of edge sequences, and must pass `k >= 1` instead of `maxCount >= 2`. Randomized differential tests check Yen's costs against a brute-force enumeration of all simple paths, and bidirectional costs against `ShortestPath`.
