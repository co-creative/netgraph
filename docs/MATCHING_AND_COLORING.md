# Matching and coloring

A matching pairs vertices along edges so that no vertex is used twice: people with shifts, jobs with machines. A coloring gives every vertex a color so that no edge joins two vertices of the same color: exams in time slots, frequencies for neighboring transmitters. Both work on undirected graphs.

```csharp
using Net.Code.Graph;

var shifts = Graph.CreateUndirected<string>(
    [("Ann", "Mon"), ("Ann", "Tue"), ("Bo", "Mon"), ("Cy", "Tue"), ("Cy", "Wed")]);

var best = shifts.HopcroftKarpMaximumBipartiteMatching(vertex => vertex is "Ann" or "Bo" or "Cy");
Console.WriteLine(string.Join(", ", best.Edges.Select(edge => $"{edge.Source}-{edge.Target}"))); // Ann-Tue, Bo-Mon, Cy-Wed

var quick = shifts.GreedyMaximalMatching();
Console.WriteLine(string.Join(", ", quick.Edges.Select(edge => $"{edge.Source}-{edge.Target}"))); // Ann-Mon, Cy-Tue

var exams = Graph.CreateUndirected<string>([("Math", "Physics"), ("Physics", "Chemistry"), ("Chemistry", "Math"), ("Chemistry", "Biology")]);
var slots = exams.GreedyColoring();
Console.WriteLine($"{slots.ColorCount} slots; Biology in slot {slots.GetColor("Biology")}"); // 3 slots; Biology in slot 0
```

## Methods

| Method | Returns |
|---|---|
| `GreedyMaximalMatching()` | `MatchingResult<TVertex, TEdge>`: a maximal matching, found greedily. |
| `HopcroftKarpMaximumBipartiteMatching(isLeftPartition)` | `MatchingResult<TVertex, TEdge>`: a maximum matching of a bipartite graph. |
| `GreedyColoring()` | `GraphColoringResult<TVertex>`: a color for every vertex. |

`MatchingResult` holds the matched `Edges`, as they are stored in the graph, the `MatchedVertices`, and the `Size`, which is the number of matched edges. Hopcroft–Karp also sets `VertexCover`, a set of vertices that touches every edge and has as many vertices as the matching has edges, which proves that no larger matching exists (König's theorem); it is `null` for the greedy matching. `GraphColoringResult` holds `Colors`, a dictionary from vertex to color, `GetColor(vertex)` and `ColorCount`. Colors are numbers from 0.

## Matching

A maximal matching cannot be extended by adding an edge; a maximum matching has the most edges possible. They are not the same. In the example, the greedy matching pairs Ann with Monday and Cy with Tuesday, and then Bo has nothing left, although a better assignment covers all three people.

`GreedyMaximalMatching` takes the edges in insertion order and keeps every edge whose two ends are still free. It skips self-loops. Its matching has at least half as many edges as a maximum matching.

`HopcroftKarpMaximumBipartiteMatching` finds a maximum matching when the graph is bipartite. `isLeftPartition` returns `true` for the vertices on one side. Every edge must join the two sides; otherwise the method throws `ArgumentException` on `isLeftPartition`. The search for augmenting paths uses no recursion, so long alternating paths cannot overflow the stack, and an optional `CancellationToken` as the last argument is checked once per phase. When `GreedyColoring` uses two colors, the graph is bipartite and the colors are its two sides.

`graph run bipartite-matching` runs Hopcroft–Karp on a graph file, and `graph run maximal-matching` the greedy matching. Without `--left-key`, the bipartite test chooses the sides, and a graph with a cycle of odd length is an algorithm error whose hint names the cycle; with `--left-key side`, the vertices whose `side` attribute is `true` or `1` form the left side. On the [matching-bipartite.dot](graph-theory/dot/matching-bipartite.dot) sample:

```bash
graph run bipartite-matching --input matching-bipartite.dot --verify
```

```text
inputDirected: false
left: U1, U2, U3
right: V1, V2, V3
matchingSize: 3
match: U1 -- V2
match: U2 -- V3
match: U3 -- V1
vertexCover: U1, U2, U3
verification: valid (optimal)
```

## Coloring

`GreedyColoring` visits the vertices in the order they were added and gives each the smallest color that none of its colored neighbors has. It never needs more colors than the highest degree plus one, but it does not always find the fewest, which is a hard problem for large graphs; [`MinimumColoring`](EXACT_ANSWERS.md#the-fewest-colors) searches for the fewest. The result depends on the order: a bipartite graph can get three or more colors when the vertices were added in an unlucky order, so more than two colors does not prove that a graph is not bipartite. A self-loop makes coloring impossible, so the method throws `InvalidOperationException` when it finds one.

## Checking the results

`Verify(graph)` on a matching checks that the matched edges are edges of the graph and share no vertex, and with a `VertexCover` that the cover touches every edge and is as large as the matching: the claim is then `Optimal`, and `Feasible` without a cover. On a coloring it checks that no edge joins two vertices of the same color, which is `Feasible`: it does not prove that fewer colors are impossible. [Checking results](CHECKING_RESULTS.md) lists every check.

## Complexity

| Method | Time |
|---|---|
| `GreedyMaximalMatching` | `O(V + E)` |
| `HopcroftKarpMaximumBipartiteMatching` | `O(V · E)`; the textbook `O(E · √V)` bound is not guaranteed, because a phase may augment along a path longer than the shortest |
| `GreedyColoring` | `O(V + E)` |

## See also

- [Maximum flow and minimum cut](MAX_FLOW_MIN_CUT.md), which solves assignment problems with capacities
- [Assignment](ASSIGNMENT.md), which pairs rows with columns of a cost matrix at the lowest total cost
- Graph theory: [types of graphs](graph-theory/types-of-graphs.md) and [cut vertices, bridges and matchings](graph-theory/weak-points-and-matchings.md)
