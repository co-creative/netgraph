## Why

People who move from QuikGraph still miss a few features. The page for them lists five that are graph algorithms:
condensing weak components, merging the paths through vertices they want to hide, covering a graph with several trails,
random walks with other rules than uniform and weighted, and random spanning trees. The roadmap promised them.

## What Changes

- **`Condensation(ComponentKind)`** condenses weak components as well as strong ones.
- **`MergePaths(keep)`** on directed graphs: a graph of the kept vertices, with one edge for every path between them that
  passes only hidden vertices, carrying the edges it stands for.
- **`EulerianTrailCover()`** on directed and undirected graphs: the fewest trails that together use every edge exactly
  once.
- **`VanishingRandomWalk(start, steps, factor)`**, where a used edge loses weight, and **`RoundRobinWalk(start, steps)`**,
  where every vertex takes its edges in turn.
- **`RandomSpanningForest()`** on undirected graphs and **`RandomSpanningTree(root)`** on directed graphs, by Wilson's
  algorithm (cycle popping): every spanning tree equally likely, or in proportion to the product of its weights.
- **The tool:** `graph run merge-paths`, `trail-cover` and `random-tree`; `random-walk` gains `--vanishing-factor` and
  `--round-robin`; the question `trail-cover` in the catalogue.

Everything is an addition; nothing breaks.

## Capabilities

### New Capabilities
- `graph-structure-extras`: weak condensation, path merging and trail covers.
- `random-structures`: random walks with other rules, and random spanning trees.

### Modified Capabilities
- `cli-algorithm-commands`: three new `run` commands and two options.

## Impact

Library, tool (payloads, schemas, catalogue, overlays), and the structure, traversal, spanning-tree and QuikGraph pages.

## Divergences from QuikGraph

- `CondensateEdges` removes hidden vertices one by one, so around a cycle of hidden vertices it can produce paths that
  pass a hidden vertex twice, depending on the order of removal. `MergePaths` lists each path that passes no hidden
  vertex twice.
- `EulerianTrailAlgorithm` needs temporary edges added to the graph by the caller, and on a simple path of two edges it
  returns no trail. `EulerianTrailCover` leaves the graph alone, always covers every edge, uses the fewest trails, and
  also takes undirected graphs.
- `VanishingWeightedMarkovEdgeChain` changes the caller's weight dictionary. Ours keeps the weights to the walk.
- `CyclePoppingRandomTreeAlgorithm` does not end when a vertex cannot reach the root with the edges it draws. Ours checks
  first and throws.

## Non-goals

Flow augmentors and balancing (building blocks of matching and flow algorithms the library solves directly), the Data
(ADO.NET schema graphs) and Petri net packages: none is a graph algorithm that this library's users would look for here.
Edge predicates as custom chains: implicit search already lets a caller write its own walk.
