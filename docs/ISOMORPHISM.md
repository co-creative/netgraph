# Isomorphism

Two graphs are isomorphic when they are the same graph with different vertex names: some one-to-one renaming of the vertices of the first turns its edges into exactly the edges of the second. A square drawn as `a-b-c-d` and one drawn as `1-3-2-4` are isomorphic; a square and a path of four vertices are not. Subgraph isomorphism asks the related question of where a small pattern graph occurs inside a larger one, such as every triangle in a network. Both work on directed and undirected graphs, and both use the VF2 algorithm of Cordella, Foggia, Sansone and Vento.

```csharp
using Net.Code.Graph;

var ring = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a")]);
var square = Graph.CreateUndirected<string>([("1", "3"), ("3", "2"), ("2", "4"), ("4", "1")]);
var path = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d")]);

var result = ring.FindIsomorphism(square);
Console.WriteLine(result.IsIsomorphic); // True
Console.WriteLine(string.Join(", ", result.Mapping.Select(pair => $"{pair.Key}->{pair.Value}"))); // a->1, b->3, c->2, d->4
Console.WriteLine(ring.IsIsomorphicTo(path)); // False

var network = Graph.CreateUndirected<string>([("A", "B"), ("B", "C"), ("C", "A"), ("C", "D"), ("D", "B")]);
var triangle = Graph.CreateUndirected<string>([("x", "y"), ("y", "z"), ("z", "x")]);
var matches = network.FindSubgraphIsomorphisms(triangle).ToList();
Console.WriteLine(matches.Count); // 12
Console.WriteLine(string.Join(", ", matches.Select(m => string.Concat(m.Values.Order())).Distinct())); // ABC, BCD
```

## Methods

| Method | Returns |
|---|---|
| `IsIsomorphicTo(other)` | `true` when the two graphs are isomorphic. |
| `FindIsomorphism(other)` | `IsomorphismResult<TVertex>`: `IsIsomorphic` and the `Mapping` from the vertices of this graph to the vertices of `other`. |
| `FindSubgraphIsomorphisms(pattern)` | A lazily evaluated sequence of mappings, each an `IReadOnlyDictionary<TVertex, TVertex>` from the vertices of `pattern` to vertices of this graph. |

Each method exists for directed graphs and for undirected graphs; both graphs must be of the same kind. They must use the same vertex type, but may use different edge types, so a graph of plain edges can be compared with a graph of weighted ones. Every method also takes the optional parameters `vertexMatch`, `edgeMatch` and `cancellationToken`, described below. The same methods are available as `graph.Algorithms().Structure().FindIsomorphism(other)` and so on.

When the graphs are not isomorphic, `IsIsomorphic` is `false` and `Mapping` is empty. Two empty graphs are isomorphic, with an empty mapping.

`Verify(graph, other)` checks that `Mapping` is a one-to-one mapping that carries the edges of each graph onto edges of the other, which is a witness that the graphs are isomorphic. "Not isomorphic" has no short proof, so verifying that answer reports claim `Unverifiable` and is not valid ([Checking results](CHECKING_RESULTS.md)).

## What counts as the same

The mapping must carry every edge onto an edge, and the number of edges must match pair by pair. Between two vertices joined by two parallel edges, the images must be joined by two parallel edges too, and a vertex with a self-loop must map to a vertex with the same number of self-loops. In a directed graph, an edge from `u` to `v` must map to an edge from the image of `u` to the image of `v`, so a chain `a → b → c` is not isomorphic to `a → b ← c`, although the two are the same when read as undirected.

Before searching, the methods compare cheap invariants: the number of vertices, the number of edges and the sorted list of degrees (out-degree and in-degree for a directed graph). Many pairs of graphs that differ fail one of these checks at once. Then color refinement gives every vertex a color: it starts from the degree and, round by round, splits vertices of one color by the colors of their neighbors. Both graphs must end with the same number of vertices of each color, and the search maps a vertex only to a vertex of its own color, which on most graphs leaves one candidate per vertex. Graphs that pass all of this can still differ: a cycle of six vertices and two separate triangles have the same counts, degrees and colors, and only the search tells them apart.

## Finding a pattern

`FindSubgraphIsomorphisms` finds the places where `pattern` occurs as an induced subgraph: every mapping sends the pattern's vertices to distinct vertices of the graph, and for every pair of pattern vertices the number of edges between them equals the number of edges between their images. Zero must match zero, so the graph may not have an extra edge among the matched vertices. That is the subgraph isomorphism VF2 defines. It means that a path of three vertices does not occur in a triangle, because the triangle's third edge would join the ends of the path. A pattern that is larger than the graph, or has more edges, yields nothing.

Every symmetry of the pattern gives a separate mapping. A triangle can be laid onto each triangle of the graph in six ways, which is why the example finds 12 mappings for its two triangles; group the mappings by their set of image vertices to count each occurrence once. The sequence is evaluated lazily, so `First()` or `Take(10)` stops the search as soon as enough mappings are found. An empty pattern yields one empty mapping.

## Matching labels

Vertices and edges often carry meaning that a renaming must keep: an atom's element, a road's type, a weight. `vertexMatch` receives a vertex of the first graph, or of the pattern, and a candidate image, and must return `true` for the pair to be used. `edgeMatch` does the same for an edge and a candidate image edge. Between parallel edges, the edges are paired one to one so that every pair satisfies `edgeMatch`.

```csharp
using Net.Code.Graph;

var molecule = Graph.CreateUndirected<string, Bond>([new("C1", "C2", 1), new("C2", "O1", 1), new("O1", "H1", 1), new("C1", "O2", 2)]);
var hydroxyl = Graph.CreateUndirected<string, Bond>([new("C", "O", 1), new("O", "H", 1)]);

static bool SameElement(string pattern, string atom) => pattern[0] == atom[0];

var found = molecule.FindSubgraphIsomorphisms(
    hydroxyl,
    vertexMatch: SameElement,
    edgeMatch: (bond, image) => bond.Order == image.Order);

foreach (var match in found)
{
    Console.WriteLine(string.Join(", ", match.Select(pair => $"{pair.Key}={pair.Value}"))); // C=C2, O=O1, H=H1
}

record Bond(string Source, string Target, int Order) : IEdge<string>;
```

The pattern asks for a carbon bonded once to an oxygen that is bonded to a hydrogen. The oxygen `O2` is excluded twice over: it has no hydrogen, and its bond to `C1` is a double bond.

## Order and determinism

The search takes the vertices of the first graph, or the pattern, in a fixed order: breadth-first through each component, starting from the vertex whose color is rarest and, among those, whose degree is highest. Subgraph search has no colors and starts from the vertex with the highest degree. It tries candidates in the insertion order of the second graph's vertices. The first mapping that `FindIsomorphism` returns, and the order of the mappings from `FindSubgraphIsomorphisms`, are therefore the same on every run. The keys of each mapping are in the insertion order of the first graph's, or the pattern's, vertices, and are compared with that graph's vertex comparer.

## Cancellation

No algorithm is known that decides graph isomorphism quickly on every input, and finding a pattern is hard in general. On typical graphs the invariants and the VF2 pruning rules make the search fast, but some highly symmetric graphs can take very long. Every method takes a `CancellationToken` as its last parameter and throws `OperationCanceledException` when it is cancelled. For `FindSubgraphIsomorphisms`, the token is checked while the sequence is enumerated.

```csharp
using System.Threading;
using Net.Code.Graph;

var first = Graph.CreateDirected<int>([(1, 2), (2, 3), (3, 1)]);
var second = Graph.CreateDirected<int>([(7, 9), (9, 8), (8, 7)]);

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
Console.WriteLine(first.IsIsomorphicTo(second, cancellationToken: timeout.Token)); // True
```

## On the command line

`graph run isomorphism` compares two graph files and prints whether they are isomorphic and, if they are, the mapping from the vertices of the first file to the vertices of the second. Both files must be directed, or both undirected. With `--json` it prints an object with `inputDirected`, `isIsomorphic` and `mapping`.

```bash
graph run isomorphism first.dot second.graphml
graph run isomorphism first.dot second.dot --json
```

## Complexity

| Method | Time | Extra memory |
|---|---|---|
| Invariant checks and color refinement | `O((V + E) log V)` per round, at most 16 rounds | `O(V + E)` |
| `IsIsomorphicTo`, `FindIsomorphism` | exponential in the worst case; on typical graphs the pruning rules keep the search far below that | `O(V + E)` |
| `FindSubgraphIsomorphisms` | exponential in the size of the pattern in the worst case; no color refinement, because a pattern vertex may match a host vertex of higher degree | `O(V + E)` for the two graphs, plus one candidate list per pattern vertex |

`edgeMatch` adds a small bipartite matching for each group of parallel edges. The search does not recurse, so its stack use does not grow with the size of the graphs.

## See also

- [Structure](STRUCTURE_ANALYSIS.md), for components and other structural properties to compare first
- [Typical graph problems](PROBLEMS.md)
- Graph theory: [beyond the basics](graph-theory/beyond-the-basics.md)
