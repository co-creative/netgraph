# Traversal

`BreadthFirst` and `DepthFirst` list the vertices reachable from a start vertex, each once, in breadth-first or depth-first order. Both work on directed and undirected graphs.

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>([("A", "B"), ("A", "C"), ("B", "D"), ("C", "D"), ("E", "A")]);

Console.WriteLine(string.Join(", ", graph.BreadthFirst("A"))); // A, B, C, D
Console.WriteLine(string.Join(", ", graph.DepthFirst("A"))); // A, B, D, C
Console.WriteLine(graph.BreadthFirst("A").Count); // 4
```

## Methods

| Method | Returns |
|---|---|
| `graph.BreadthFirst(start)` | `BreadthFirstTraversalResult<TVertex>`: vertices in order of their distance in edges from `start`. |
| `graph.DepthFirst(start)` | `DepthFirstTraversalResult<TVertex>`: vertices in depth-first pre-order. |

Each result is the visit order itself: an `IReadOnlyList<TVertex>` that can be enumerated, indexed and counted. `VisitOrder` returns the same list.

## Behaviour

The start vertex must be in the graph; otherwise both methods throw `ArgumentException` with the parameter name `start`. Only vertices reachable from the start are visited: in a directed graph, along the edge directions. `E` in the example points to `A` but cannot be reached from it, so it is not listed. To cover a graph that is not connected, start a traversal from each vertex not yet visited, or use the [components](STRUCTURE_ANALYSIS.md).

The order is deterministic. Neighbours are visited in the order their edges were added: outgoing edges in a directed graph, incident edges in an undirected graph. Depth-first search visits a vertex, then descends into its first unvisited neighbour before it tries the next.

Each vertex is visited once, so cycles are safe. Two vertices are the same vertex when the graph's `VertexComparer`, chosen when the graph is created, says they are equal. Both traversals are iterative, so a path of a million vertices does not overflow the stack.

Both run in `O(|V| + |E|)` time for the part of the graph they reach.

## See also

- [Shortest paths](SHORTEST_PATHS.md)
- [Structure analysis](STRUCTURE_ANALYSIS.md)
- [Graph theory: traversal and reachability](graph-theory/03-traversal-and-reachability.md)
