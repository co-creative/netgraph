# Minimum Spanning Trees Behavior

This document describes current minimum spanning tree (MST) behavior in the current implementation.

## Supported Algorithm

The current implementation provides Kruskal and Prim minimum spanning forest algorithms on `IReadOnlyUndirectedGraph<TVertex, TEdge>`.

## API

Use `KruskalMinimumSpanningForest(weightSelector, vertexComparer?)` or `PrimMinimumSpanningForest(weightSelector, vertexComparer?)`, which both return `MinimumSpanningForestResult<TVertex, TEdge>`.

## Result Contract

`Edges` contains selected forest edges in deterministic selection order, `TotalWeight` is the sum of selected edge weights, `ComponentCount` is the connected component count of the input graph, `VertexCount` is the number of vertices considered by the algorithm, and `IsSpanningTree` is `true` when the input graph is connected (`ComponentCount <= 1`).

## Weight and Determinism Rules

Edge weights must be finite (`NaN`/`Infinity` are rejected), but negative weights are supported. Equal-weight ties are resolved by edge discovery order, which corresponds to edge insertion order in `UndirectedGraph`.

## Disconnected Graph Semantics

Disconnected graphs produce a minimum spanning forest. In that case `IsSpanningTree` is `false`, and `ComponentCount` reflects all components, including isolated vertices.

## See Also

- [Structure Analysis](STRUCTURE_ANALYSIS.md)
- [Complexity Notes](COMPLEXITY.md)
- [Graph Theory: Types of Graphs](graph-theory/06-types-of-graphs.md)
