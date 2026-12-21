# Weak points and matchings

This chapter covers two ideas on undirected graphs. A single point of failure is a vertex or an edge whose loss splits a network in two. A matching pairs vertices along edges so that no vertex is used twice, such as suppliers with customers. Each idea comes with a small example: the single points of failure of a network, and the largest number of suppliers that can each get a customer at the same time.

## Cut vertices, bridges and matchings

A cut vertex, also called an articulation point, is a vertex whose removal leaves the graph with more connected components than before. A bridge is an edge with the same property. Both are single points of failure: every path between the two sides runs through them. Depth-first search finds all of them in one pass, in `O(|V| + |E|)` time, by recording for every vertex the earliest vertex its subtree can reach without going back through its parent; a vertex is a cut vertex when one of its children cannot reach anything above it, because that child's subtree is then connected to the rest only through it.

In the graph below, the Weak points view marks the cut vertices and bridges. This graph is a tree, so every edge is a bridge and every vertex that is not a leaf is a cut vertex: removing `C` alone separates `D` and the `E`–`F` branch from the rest.

```dot live view=weak height=320
graph CutVertexBridge {
  graph [label="Articulation points and bridges playground"];

  A -- B;
  B -- C;
  C -- D;
  C -- E;
  E -- F;
}
```

A matching is a set of edges of which no two share a vertex: each supplier is paired with at most one customer and each customer with at most one supplier. A maximal matching cannot be extended by adding another edge; a maximum matching has the largest possible number of edges. Every maximum matching is maximal, but not the other way round, and the gap between the two is the number of orders lost. A greedy algorithm, which takes any edge that still fits, finds a maximal matching quickly. The Hopcroft–Karp algorithm finds a maximum matching in a bipartite graph; the textbook version runs in `O(|E| √|V|)` time.

In the graph below, suppliers `U1` to `U3` can each serve some of the customers `V1` to `V3`.

```dot live height=300
graph MatchingBipartite {
  graph [label="Bipartite matching playground"];

  U1 -- V1;
  U1 -- V2;
  U2 -- V2;
  U2 -- V3;
  U3 -- V1;
}
```

## Networks and suppliers as undirected graphs

Both questions use undirected graphs: a link fails in both directions, and a pairing is mutual.

```csharp
using Net.Code.Graph;

var network = Graph.CreateUndirected<string>([("A", "B"), ("B", "C"), ("C", "D"), ("C", "E"), ("E", "F")]);

Console.WriteLine(string.Join(", ", network.ArticulationPoints().Order())); // B, C, E
Console.WriteLine(network.Bridges().Count); // 5
```

## Finding weak points and pairing suppliers

Find the single points of failure, then compare a greedy assignment with the best possible one:

```csharp tab="C#"
using Net.Code.Graph;

var network = Graph.CreateUndirected<string>([("A", "B"), ("B", "C"), ("C", "D"), ("C", "E"), ("E", "F")]);
var weak = network.AnalyzeConnectivity();
Console.WriteLine($"Cut vertices: {string.Join(", ", weak.ArticulationPoints.Order())}"); // Cut vertices: B, C, E

var supply = Graph.CreateUndirected<string>([("U1", "V1"), ("U1", "V2"), ("U2", "V2"), ("U2", "V3"), ("U3", "V1")]);
var greedy = supply.GreedyMaximalMatching();
var best = supply.HopcroftKarpMaximumBipartiteMatching(vertex => vertex.StartsWith('U'));
Console.WriteLine($"Greedy: {greedy.Size} pairs, best: {best.Size} pairs"); // Greedy: 2 pairs, best: 3 pairs
Console.WriteLine(string.Join(", ", best.Edges.Select(e => $"{e.Source}-{e.Target}").Order())); // U1-V2, U2-V3, U3-V1
```

```bash tab="Command line"
graph run cut-vertices --input cut-vertex-bridge.dot
graph run bridges --input cut-vertex-bridge.dot
graph run maximal-matching --input matching-bipartite.dot
graph run bipartite-matching --input matching-bipartite.dot
```

The greedy matching takes `U1–V1` first, which leaves `U3` with no free customer; the maximum matching gives `V1` to `U3` instead and serves every supplier. Hopcroft–Karp needs to know which side each vertex is on, here every vertex whose name starts with `U`. The commands run on [cut-vertex-bridge.dot](dot/cut-vertex-bridge.dot) and [matching-bipartite.dot](dot/matching-bipartite.dot); on the command line, `maximal-matching` is the greedy matching and `bipartite-matching` the maximum one. `bipartite-matching` finds the two sides itself with the bipartite test, or reads them from a vertex attribute named with `--left-key`, and prints `matchingSize: 3` with the pairs `U1 -- V2`, `U2 -- V3` and `U3 -- V1`, the same as the library. It also prints a vertex cover of three vertices, `U1, U2, U3`: every edge touches one of them, so no matching can have more than three edges.

## Try it

Open the [network in the playground](https://co-creative.github.io/netgraph/playground/?sample=cut-vertex-bridge&ask=weak) and add `A -- D;`. The cycle `A–B–C–D` now carries traffic around any single failure on it: `B` stops being a cut vertex, and the bridges on the loop disappear. Then open the [supplier graph](https://co-creative.github.io/netgraph/playground/?sample=matching-bipartite&ask=matching) and move the edge `U1 -- V1;` to the end of the text. The greedy matching now finds all three pairs: greedy results depend on the order of the input, maximum matchings do not.
