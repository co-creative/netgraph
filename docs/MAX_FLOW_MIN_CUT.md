# Maximum Flow and Minimum Cut

This document describes the max-flow/min-cut support added in Phase `P13`.

## Supported Algorithm

The current max-flow/min-cut implementation uses Edmonds-Karp on directed graphs.

## API

```csharp
var result = graph.Algorithms().Flow().EdmondsKarpMaxFlow(
    source,
    sink,
    edge => edge.Capacity);
```

Or directly via extension:

```csharp
var result = graph.EdmondsKarpMaxFlow(source, sink, edge => edge.Capacity);
```

## Preconditions

`source` and `sink` must exist in the graph (otherwise `ArgumentException` on `source`/`sink`), and they must be different vertices (`ArgumentException` on `sink`). Capacities must be finite and non-negative (`ArgumentOutOfRangeException` on `capacitySelector`).

## Result Contract

`MaxFlowResult<TVertex, TEdge>` exposes:

`MaxFlow` (computed maximum-flow value), `EdgeFlows` (per-edge flow values for original edges), `MinCutEdges` (edges crossing from source partition to sink partition), and partition views via `SourcePartition` and `SinkPartition`.

## Determinism Notes

Augmenting paths are discovered with breadth-first search (BFS) over outgoing residual arcs. Edge exploration follows graph edge enumeration order, which maps to edge insertion order in `DirectedAdjacencyGraph`.

## See Also

- [Shortest Paths](SHORTEST_PATHS.md)
- [Complexity Notes](COMPLEXITY.md)
