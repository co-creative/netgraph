# Minimum Spanning Trees Behavior

This document describes current MST behavior in the MVP implementation.

## Supported Algorithm

- Kruskal minimum spanning forest on `IReadOnlyUndirectedGraph<TVertex, TEdge>`

## API

- `KruskalMinimumSpanningForest(weightSelector, vertexComparer?)`
- Returns `MinimumSpanningForestResult<TVertex, TEdge>`

## Result Contract

- `Edges`: selected forest edges in deterministic selection order.
- `TotalWeight`: sum of selected edge weights.
- `ComponentCount`: connected component count of the input graph.
- `VertexCount`: number of vertices considered by the algorithm.
- `IsSpanningTree`: `true` when the input graph is connected (`ComponentCount <= 1`).

## Weight and Determinism Rules

- Edge weights must be finite (`NaN`/`Infinity` are rejected).
- Negative weights are supported.
- Equal-weight ties are resolved by edge discovery order.
- In `UndirectedGraph`, this corresponds to edge insertion order.

## Disconnected Graph Semantics

- Disconnected graphs produce a minimum spanning forest.
- `IsSpanningTree` is `false` and `ComponentCount` reflects all components, including isolated vertices.
