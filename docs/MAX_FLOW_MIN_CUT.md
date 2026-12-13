# Maximum Flow and Minimum Cut

`EdmondsKarpMaxFlow` finds the maximum flow from a source to a sink in a directed graph whose edges have capacities, and the minimum cut that limits it. It uses the Edmonds-Karp algorithm and runs in `O(|V| · |E|²)` time. Capacities are `double` values.

## API

Call `graph.EdmondsKarpMaxFlow(source, sink, edge => edge.Capacity)`, or the same algorithm through the facade as `graph.Algorithms().Flow().EdmondsKarp(source, sink, edge => edge.Capacity)`:

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string, Pipe>(
[
    new("S", "A", 10), new("S", "B", 5), new("A", "B", 15),
    new("A", "T", 4), new("B", "T", 10),
]);

var result = graph.EdmondsKarpMaxFlow("S", "T", edge => edge.Capacity);
Console.WriteLine(result.MaxFlow); // 14
Console.WriteLine(string.Join(", ", result.SourcePartition.Order())); // A, B, S

record Pipe(string Source, string Target, double Capacity) : IEdge<string>;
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
