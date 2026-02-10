# Maximum Flow and Minimum Cut

This document describes the max-flow/min-cut support added in Phase `P13`.

## Supported Algorithm

- Edmonds-Karp (directed graphs)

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

- `source` must exist in the graph; otherwise `ArgumentException` (`source`).
- `sink` must exist in the graph; otherwise `ArgumentException` (`sink`).
- `source` and `sink` must be different vertices; otherwise `ArgumentException` (`sink`).
- capacities must be finite and non-negative; otherwise `ArgumentOutOfRangeException` (`capacitySelector`).

## Result Contract

`MaxFlowResult<TVertex, TEdge>` exposes:

- `MaxFlow`: computed maximum flow value.
- `EdgeFlows`: per-edge flow values for original edges.
- `MinCutEdges`: edges crossing from source partition to sink partition.
- `SourcePartition`: residual-network source side.
- `SinkPartition`: residual-network sink side.

## Determinism Notes

- Augmenting paths are discovered with BFS over outgoing residual arcs.
- Edge exploration follows graph edge enumeration order.
- In `DirectedAdjacencyGraph`, this maps to edge insertion order.
