# Maximum flow and minimum cut

`EdmondsKarpMaxFlow` finds the most that can flow from a source to a sink in a directed graph whose edges have capacities, such as pipes, links or lanes, and the minimum cut: the cheapest set of edges whose removal separates the sink from the source. The two are equal, so the cut shows which edges limit the flow.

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

The flow is 14: at most 4 can leave `A` directly for `T`, and at most 10 can enter `T` from `B`. Those two edges, `A -> T` and `B -> T`, are the minimum cut.

## Methods

| Method | Returns |
|---|---|
| `EdmondsKarpMaxFlow(source, sink, capacity)` | `MaxFlowResult<TVertex, TEdge>` |

The result holds `MaxFlow`, the value of the flow; `EdgeFlows`, the flow on every edge of the graph; `MinCutEdges`, the edges that cross from the source side to the sink side; and `SourcePartition` and `SinkPartition`, the vertices on each side of the cut; `Source` and `Sink` name the two ends. `Verify(graph, capacity)` checks capacities, flow conservation and that the flow equals the capacity of the cut, which proves both optimal ([Checking results](CHECKING_RESULTS.md)). The same algorithm is available as `graph.Algorithms().Flow().EdmondsKarp(...)`.

## Behavior

Capacities are `double` values and must be finite and non-negative; otherwise the method throws `ArgumentOutOfRangeException` on `capacitySelector`. The source and the sink must be in the graph (`ArgumentException` on `source` or `sink`) and must be different vertices (`ArgumentException` on `sink`).

The algorithm repeatedly finds the shortest augmenting path with a breadth-first search over the remaining capacity, exploring edges in insertion order, so the same graph always gives the same flow. The source partition lists its vertices in the order that search reaches them, and it uses the graph's vertex comparer, so a `source` that equals a graph vertex without being the same object still lands on the source side only. An optional `CancellationToken` as the last argument is checked before each augmenting path; a canceled call throws `OperationCanceledException`. Undirected networks are modeled with an edge in each direction. To give a vertex a capacity, split it into an incoming and an outgoing vertex joined by one edge with that capacity.

## On the command line

`graph run max-flow` computes the flow of a directed graph file, reading each edge's capacity from the attribute `capacity`, or another one named with `--capacity-key`. The [flow-network.dot](graph-theory/dot/flow-network.dot) sample has the capacities of the example above, with the source named `Warehouse` and the sink `Store`:

```bash
graph run max-flow --input flow-network.dot --source Warehouse --target Store --verify
```

```text
source: Warehouse
target: Store
maxFlow: 14
sourceSide: Warehouse, A, B
sinkSide: Store
cutEdges: A -> Store, B -> Store
flow: Warehouse -> A = 9
flow: Warehouse -> B = 5
flow: A -> B = 5
flow: A -> Store = 4
flow: B -> Store = 10
verification: valid (optimal)
```

An edge without a capacity, and an undirected file, are algorithm errors (exit code 4). With `--json`, `edgeFlows` lists the edges that carry flow and `minCut` the two sides and the cut edges ([The graph tool](GRAPH_CLI.md#run)).

## Complexity

`O(V · E²)` time and `O(V + E)` memory.

## See also

- [Matching and coloring](MATCHING_AND_COLORING.md), for assignments without capacities
- [Measurements](MEASUREMENTS.md), whose connectivity methods are built on maximum flow
- [Graph theory: advanced concepts](graph-theory/beyond-the-basics.md)
