# Traversal

`BreadthFirst` and `DepthFirst` list the vertices reachable from a start vertex, each once, in breadth-first or depth-first order. `RandomWalk` wanders from a start vertex along randomly chosen edges instead. All three work on directed and undirected graphs.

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
| `graph.RandomWalk(start, steps, seed)`, `graph.RandomWalk(start, steps, weight, seed)` | `RandomWalkResult<TVertex, TEdge>`: the visited `Vertices`, the `Edges` taken, `StepCount` and `End`. |

Each result is the visit order itself: an `IReadOnlyList<TVertex>` that can be enumerated, indexed and counted. `VisitOrder` returns the same list.

## Behavior

The start vertex must be in the graph; otherwise both methods throw `ArgumentException` with the parameter name `start`. Only vertices reachable from the start are visited: in a directed graph, along the edge directions. `E` in the example points to `A` but cannot be reached from it, so it is not listed. To cover a graph that is not connected, start a traversal from each vertex not yet visited, or use the [components](STRUCTURE_ANALYSIS.md).

The order is deterministic. Neighbors are visited in the order their edges were added: outgoing edges in a directed graph, incident edges in an undirected graph. Depth-first search visits a vertex, then descends into its first unvisited neighbor before it tries the next.

Each vertex is visited once, so cycles are safe. Two vertices are the same vertex when the graph's `VertexComparer`, chosen when the graph is created, says they are equal. Both traversals are iterative, so a path of a million vertices does not overflow the stack.

Both run in `O(|V| + |E|)` time for the part of the graph they reach.

## Random walks

A random walk starts at a vertex and, at every step, follows an edge chosen at random. It is the model behind PageRank, a way to sample a large graph, and a quick test of how well connected a network is: a walk that keeps returning to the same few vertices has found a trap. Each step chooses among the outgoing edges on a directed graph, and among all edges that touch the current vertex on an undirected graph, so two parallel edges make their neighbor twice as likely. With a weight selector, each edge is chosen with a probability proportional to its weight, and an edge of weight 0 is never taken. Weights must be finite and non-negative.

The walk stops after `steps` edges, or earlier at a vertex with nothing to choose, such as a vertex without outgoing edges. A vertex appears in `Vertices` once per visit, so a walk can repeat vertices and edges. With a `seed`, the same graph gives the same walk on every run and every machine; without one, every call gives a different walk. A walk takes `O(V + E)` to prepare, then `O(1)` per step, or `O(log d)` per step with weights, where `d` is the degree of the current vertex.

```csharp
using Net.Code.Graph;

var ring = Graph.CreateUndirected<string>([("A", "B"), ("B", "C"), ("C", "D"), ("D", "A")]);
var walk = ring.RandomWalk("A", steps: 6, seed: 42);
Console.WriteLine(walk.StepCount); // 6
Console.WriteLine(walk.Vertices[0]); // A
```

Two walks remember where they have been. `VanishingRandomWalk(start, steps, factor)` multiplies the weight of an edge by `factor` every time it takes it, so the walk spreads over the graph instead of going back and forth; with factor 0 it never takes an edge twice. A step takes `O(d)`. `RoundRobinWalk(start, steps)` uses no chance at all: every vertex sends the walk along its edges in turn, in insertion order, which is also called a rotor-router walk. It visits every vertex of a connected undirected graph if it gets enough steps, and takes `O(1)` per step.

```csharp
using Net.Code.Graph;

var star = Graph.CreateUndirected<string>([("Hub", "A"), ("Hub", "B"), ("Hub", "C")]);
Console.WriteLine(string.Join(" ", star.RoundRobinWalk("Hub", steps: 6).Vertices)); // Hub A Hub B Hub C Hub

var ring = Graph.CreateUndirected<string>([("A", "B"), ("B", "C"), ("C", "A")]);
Console.WriteLine(ring.VanishingRandomWalk("A", steps: 100, factor: 0, seed: 1).StepCount); // 3
```

`graph run random-walk` has both, as `--vanishing-factor` and `--round-robin`.

## See also

- [Shortest paths](SHORTEST_PATHS.md)
- [Structure](STRUCTURE_ANALYSIS.md)
- [Graph theory: traversal and reachability](graph-theory/traversal-and-reachability.md)
