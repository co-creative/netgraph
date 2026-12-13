# Cliques and vertex covers

A clique is a group of vertices that are all joined to each other: friends who all know each other, proteins that all interact, servers that all talk to each other. A maximal clique cannot take in another vertex, and a maximum clique is a largest one. A vertex cover is the opposite kind of set: it touches every edge, such as the fewest checkpoints that watch every road, or the fewest people to inform so that every friendship has one informed friend. Both work on undirected graphs.

```csharp
using Net.Code.Graph;

var friends = Graph.CreateUndirected<string>(
    [("Ann", "Bo"), ("Ann", "Cy"), ("Bo", "Cy"), ("Cy", "Di"), ("Bo", "Di"), ("Di", "Ed")]);

var cliques = friends.MaximalCliques().Select(clique => string.Join(" ", clique));
Console.WriteLine(string.Join(" | ", cliques)); // Ann Bo Cy | Bo Cy Di | Di Ed

Console.WriteLine(string.Join(", ", friends.MaximumClique())); // Ann, Bo, Cy
Console.WriteLine(string.Join(", ", friends.ApproximateMinimumVertexCover())); // Ann, Bo, Cy, Di
```

The graph has three maximal cliques: `Ann, Bo, Cy`, `Bo, Cy, Di` and `Di, Ed`. The two triangles are the maximum cliques, and the method returns the first one it finds. The vertex cover touches all six friendships with four people; the smallest cover needs three, such as `Bo, Cy, Di`.

## Methods

| Method | Returns |
|---|---|
| `MaximalCliques()` | `IEnumerable<IReadOnlyList<TVertex>>`: every maximal clique, found one at a time as the sequence is read. |
| `MaximumClique()` | `IReadOnlyList<TVertex>`: the vertices of a largest clique. |
| `ApproximateMinimumVertexCover()` | `IReadOnlyList<TVertex>`: a vertex cover at most twice the size of the smallest. |

`graph.Algorithms().Cliques()` groups the same methods as `Maximal()`, `Maximum()` and `ApproximateMinimumVertexCover()`.

## Cliques

`MaximalCliques` uses the Bron–Kerbosch algorithm with Tomita's pivot, which never lists a clique twice and skips the branches that cannot lead to a new one. The sequence is lazy: a clique is found only when the caller reads it, so a loop can stop after the first hundred, keep the largest seen before a deadline, or pass a `CancellationToken` that stops the search between two steps. The vertices of each clique come in insertion order, and the cliques in the same order on every run. Self-loops and parallel edges do not change which vertices are joined, so they are ignored, and an isolated vertex is a clique of one.

`MaximumClique` runs the same search, but drops every branch that cannot beat the largest clique found so far. Finding a maximum clique is NP-hard, which means no method is known that is fast on every graph; this one is quick on sparse graphs and on dense graphs of a few hundred vertices, and accepts a `CancellationToken` for the rest. A graph can have very many maximal cliques: twelve vertices in four groups of three, with an edge between every two vertices of different groups, already have 81.

## Vertex covers

Finding a smallest vertex cover is NP-hard too, so `ApproximateMinimumVertexCover` returns an approximation with a guarantee. It walks the edges in insertion order and, whenever an edge has neither end in the cover yet, adds both ends. The edges it picks share no vertex, and every cover must contain an end of each of them, so the result is never more than twice the size of the smallest cover. A self-loop can only be covered by its own vertex, so that vertex is always in the cover. The cover lists its vertices in insertion order. Removing a vertex cover from a graph leaves an independent set, a set of vertices no two of which are joined.

## Complexity

| Method | Time |
|---|---|
| `MaximalCliques` | `O(3^(V/3))` in the worst case, which is also the largest possible number of maximal cliques |
| `MaximumClique` | exponential in the worst case, usually far less because of the pruning |
| `ApproximateMinimumVertexCover` | `O(V + E)` |

## See also

- [Matching and coloring](MATCHING_AND_COLORING.md): the vertex cover comes from a greedy matching
- [Isomorphism](ISOMORPHISM.md), to find every copy of a given pattern
