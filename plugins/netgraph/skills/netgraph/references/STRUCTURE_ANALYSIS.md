<!-- Generated from docs/STRUCTURE_ANALYSIS.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# Structure

These methods describe how a graph is put together. On a directed graph they find a topological order, the weakly and strongly connected components, the condensation of the strong components into an acyclic graph, the transitive closure and reduction, and Eulerian trails. On every graph they answer lowest common ancestors in a tree and keep components up to date while edges are added. On an undirected graph they find the connected components, the cut vertices and bridges whose loss splits the graph, and Eulerian paths, which use every edge exactly once.

```csharp
using Net.Code.Graph;

var tasks = Graph.CreateDirected<string>(
    [("Compile", "Test"), ("Compile", "Package"), ("Test", "Deploy"), ("Package", "Deploy"), ("Lint", "Test")]);
Console.WriteLine(string.Join(", ", tasks.TopologicalSort().Order)); // Compile, Lint, Package, Test, Deploy

var network = Graph.CreateUndirected<string>(
    [("A", "B"), ("B", "C"), ("C", "A"), ("C", "D"), ("D", "E"), ("E", "F"), ("F", "D")]);
Console.WriteLine(string.Join(", ", network.ArticulationPoints())); // C, D
Console.WriteLine(string.Join(", ", network.Bridges().Select(edge => $"{edge.Source}-{edge.Target}"))); // C-D
Console.WriteLine(string.Join(", ", network.EulerianTraversal().VertexPath)); // C, B, A, C, D, E, F, D
```

## Methods

| Method | Graph | Returns |
|---|---|---|
| `TopologicalSort()` | directed | `TopologicalSortResult<TVertex>`: `Order`, `HasCycle`, `CycleVertices`, `Cycle`. |
| `WeaklyConnectedComponents()` | directed | `ConnectedComponentsResult<TVertex>`: groups of vertices joined when edge directions are ignored. |
| `StronglyConnectedComponents()` | directed | `ConnectedComponentsResult<TVertex>`: groups in which every vertex reaches every other along the arrows. |
| `Condensation()` | directed | `CondensationResult<TVertex, TEdge>`: the strong components and the acyclic graph between them. |
| `TransitiveClosure()`, `TransitiveClosure(edgeFactory)` | directed | `DirectedAdjacencyGraph`: an edge for every pair of vertices joined by a path. |
| `TransitiveReduction()` | directed, acyclic | `DirectedAdjacencyGraph`: the fewest of the original edges that keep the same reachability. |
| `ConnectedComponents()` | undirected | `ConnectedComponentsResult<TVertex>`: groups of vertices joined by a path. |
| `IncrementalConnectedComponents()` | both | `IncrementalConnectedComponents<TVertex>`: components that follow edges added later. |
| `LowestCommonAncestors(root, pairs)` | both, a tree below `root` | `LowestCommonAncestorsResult<TVertex>`: the deepest common ancestor of each pair. |
| `ArticulationPoints()` | undirected | `IReadOnlyList<TVertex>`: the cut vertices. |
| `Bridges()` | undirected | `IReadOnlyList<TEdge>`: the edges whose removal disconnects their endpoints. |
| `AnalyzeConnectivity()` | undirected | `UndirectedConnectivityResult<TVertex, TEdge>`: `ArticulationPoints` and `Bridges` from one search. |
| `EulerianTraversal()` | both | `EulerianTraversalResult<TVertex, TEdge>`: `HasEulerianPath`, `HasEulerianCircuit`, `VertexPath`, `EdgePath`. |
| `HasEulerianPath()`, `HasEulerianCircuit()` | both | `bool`. |
| `EulerianTrailCover()` | both | `EulerianTrailCoverResult<TVertex, TEdge>`: the fewest `Trails` that use every edge once, and `TrailCount`. |
| `MergePaths(keep)` | directed | A directed graph of the kept vertices with `MergedEdge<TVertex, TEdge>` edges. |
| `Bipartition()` | undirected | `BipartitionResult<TVertex>`: `IsBipartite`, the two sides `Left` and `Right`, or an `OddCycle`. |

`ConnectedComponentsResult` lists `Components` and their `ComponentCount`, and finds the component of a vertex with `GetComponentIndex(vertex)` or `TryGetComponentIndex(vertex, out index)`.

`ConnectedComponents()` on an undirected graph returns the same result type. Components are listed in the order of their first vertex, and the vertices of a component in breadth-first order from it.

## Topological order

`TopologicalSort` uses Kahn's algorithm. It starts with the vertices that have no incoming edge, in the order they were added, and places a vertex as soon as everything that points to it has been placed. On a directed acyclic graph (DAG), `HasCycle` is `false` and `Order` holds every vertex once, with every edge pointing forward.

A graph with a cycle has no topological order. Then `HasCycle` is `true`, `Order` holds the vertices that could be placed, and `CycleVertices` holds the rest: the vertices on a cycle and every vertex that waits for one. The method does not throw. In the graph `E -> A -> B`, `B <-> C`, `C -> D`, `Order` is `E, A` and `CycleVertices` is `B, C, D`. `Cycle` holds one directed cycle among them, in order, here `C, B`: the proof that no order exists. To find every vertex that lies on a cycle, take the strongly connected components with more than one vertex, plus any vertex with an edge to itself.

## Components

Weak components treat every edge as two-way; strong components use Kosaraju's algorithm. A vertex with no edges is a component of its own. A strongly connected component with more than one vertex always contains a cycle, and every directed cycle lies inside one component. A self-loop is a cycle in a component of one vertex. Both methods visit vertices in the order they were added and edges in insertion order, so the result is the same on every run.

## Components that grow

`IncrementalConnectedComponents<TVertex>` keeps the components up to date while edges are added, without searching the graph again. It is a disjoint-set (union-find) structure: `AddEdge(source, target)` joins the components of the two endpoints and returns whether it joined two different ones, and `AreConnected(first, second)`, `GetComponentSize(vertex)` and `ComponentCount` answer at any time. Create one empty, with an optional vertex comparer, or from a graph with `graph.IncrementalConnectedComponents()`, which adds its vertices and edges and takes its comparer. The structure does not watch the graph: later edges go to the structure, not to the graph. Edges count in both directions, so on a directed graph the components are the weak ones, and edges cannot be removed. Each operation takes `O(α(V))` amortized time, where the inverse Ackermann function α stays below 5 for any graph that fits in memory.

```csharp
using Net.Code.Graph;

var cables = Graph.CreateUndirected<string>([("Hall", "Lab"), ("Office", "Store")]);
var components = cables.IncrementalConnectedComponents();
Console.WriteLine(components.AreConnected("Hall", "Store")); // False
components.AddEdge("Lab", "Office");
Console.WriteLine(components.AreConnected("Hall", "Store")); // True
Console.WriteLine(components.ComponentCount); // 1
```

## Condensation

The condensation of a directed graph merges every strongly connected component into one vertex. Two components are joined by an edge when some edge of the original graph runs from one to the other, so the condensed graph shows how the cyclic knots of a graph depend on each other. It never has a cycle: a cycle between components would make them one component. `Condensation()` returns the components in the same order and with the same indexes as `StronglyConnectedComponents()`, which is a topological order of the condensed graph, so every condensed edge runs from a lower index to a higher one.

`CondensationResult.Graph` is a directed graph whose vertices are the component indexes `0`, `1`, `2` and so on. Each of its edges is a `CondensedEdge<TEdge>` with `Source` and `Target` component indexes and the original edges it stands for in `Edges`, in insertion order. Edges inside a component, self-loops included, do not appear in the condensed graph. `Condensation(ComponentKind.Weak)` merges the weakly connected components instead; no edge runs between two of them, so that graph has only vertices.

```csharp
using Net.Code.Graph;

var calls = Graph.CreateDirected<string>(
    [("Parse", "Check"), ("Check", "Parse"), ("Check", "Emit"), ("Parse", "Emit"), ("Emit", "Write")]);

var condensation = calls.Condensation();
Console.WriteLine(condensation.ComponentCount); // 3
Console.WriteLine(string.Join(", ", condensation.Components[0])); // Parse, Check
Console.WriteLine(condensation.GetComponentIndex("Write")); // 2
Console.WriteLine(string.Join(", ", condensation.Graph.Edges)); // 0 -> 1 (2 edges), 1 -> 2 (1 edge)
```

## Hiding vertices, keeping their paths

Sometimes most vertices of a graph are only steps on the way: the gateways between services, the stations where nobody gets off. `MergePaths(keep)` builds a graph of the vertices you keep, with one edge for every path between them that passes only hidden vertices. Each edge is a `MergedEdge<TVertex, TEdge>` whose `Edges` lists the original edges of the path in order. An edge between two kept vertices stays, as a path of one edge, and a path that returns to its start becomes a self-loop. No path passes a hidden vertex twice, so cycles among hidden vertices are no problem.

```csharp
using Net.Code.Graph;

var services = Graph.CreateDirected<string>(
    [("Shop", "Gateway"), ("Admin", "Gateway"), ("Gateway", "Orders"), ("Gateway", "Billing"),
     ("Orders", "Billing"), ("Billing", "Ledger"), ("Admin", "Ledger")]);

string[] keep = ["Shop", "Admin", "Ledger"];
foreach (var edge in services.MergePaths(keep.Contains).Edges)
{
    Console.WriteLine(edge);
}

// expected output:
// Shop -> Ledger (4 edges)
// Shop -> Ledger (3 edges)
// Admin -> Ledger (4 edges)
// Admin -> Ledger (3 edges)
// Admin -> Ledger (1 edge)
```

The number of paths can grow exponentially with the number of hidden vertices in a densely connected part, so pass a cancellation token when you don't know the graph. `graph run merge-paths --keep-key entry` does the same for a file, keeping the vertices whose attribute `entry` is `true`; [services.dot](https://co-creative.github.io/netgraph/graph-theory/dot/services.dot) holds this example.

## Transitive closure and reduction

The transitive closure answers "can `u` reach `v`?" for every pair at once: it has an edge from `u` to `v` whenever a path of at least one edge leads from `u` to `v`. A vertex on a cycle reaches itself, so it gets a self-loop. `TransitiveClosure()` returns a new graph of `Edge<TVertex>` values. `TransitiveClosure(edgeFactory)` keeps the graph's own edge type: where the graph already has an edge from `u` to `v` it reuses that edge object, and for every other pair it calls the factory. Edges come out grouped by source, both in vertex insertion order.

The transitive reduction goes the other way. It keeps the fewest of the original edges that still let every vertex reach the same vertices, by leaving out every edge that a longer path makes redundant, and every parallel edge after the first. It is how a dependency graph with declared shortcuts is brought back to its direct dependencies. On a directed acyclic graph the reduction is unique. A graph with a cycle has several smallest subgraphs with the same reachability, so `TransitiveReduction()` throws `InvalidOperationException` instead of picking one; reduce the condensed graph instead, as the second half of the example shows.

```csharp
using Net.Code.Graph;

var packages = Graph.CreateDirected<string>(
    [("App", "Web"), ("Web", "Core"), ("App", "Core"), ("Core", "Json"), ("App", "Json")]);

var direct = packages.TransitiveReduction();
Console.WriteLine(string.Join(", ", direct.Edges.Select(edge => $"{edge.Source}->{edge.Target}"))); // App->Web, Web->Core, Core->Json

var reach = packages.TransitiveClosure();
Console.WriteLine(reach.EdgeCount); // 6

var cyclic = Graph.CreateDirected<int>([(1, 2), (2, 1), (2, 3), (1, 3), (3, 4), (1, 4)]);
var reduced = cyclic.Condensation().Graph.TransitiveReduction();
Console.WriteLine(string.Join(", ", reduced.Edges.Select(edge => $"{edge.Source}->{edge.Target}"))); // 0->1, 1->2
```

QuikGraph rejects cyclic graphs for both operations. Net.Code.Graph computes the closure of any directed graph and rejects cycles only for the reduction; [decision 0010](https://github.com/co-creative/netgraph/blob/master/dev/decisions/0010-condensation-and-transitive-graphs.md) records why.

## Lowest common ancestors

In a rooted tree, the lowest common ancestor (LCA) of two vertices is the deepest vertex that has both of them below it, where a vertex counts as below itself. It answers questions such as the nearest manager two employees share, the most recent common ancestor in a family tree, or the smallest folder that holds two files. `LowestCommonAncestors(root, pairs)` answers many pairs at once with Tarjan's offline algorithm: one depth-first pass over the tree, with a disjoint-set structure that tracks the ancestor of every finished part.

On a directed graph the edges point from parent to child, and the tree is everything reachable from the root. On an undirected graph the tree is the component of the root, hung from it. Either way the part that is searched must be a tree: a vertex reached twice, a cycle, a self-loop or two parallel edges make the method throw `InvalidOperationException`. A vertex that is not below the root has no ancestor in the tree, so `TryGetAncestor` returns `false` for its pairs. The root and every vertex of a pair must be in the graph. The result answers by the position of a pair in the list that was passed, or by the two vertices in either order.

```csharp
using Net.Code.Graph;

var family = Graph.CreateDirected<string>(
    [("Ada", "Ben"), ("Ada", "Cleo"), ("Ben", "Dan"), ("Ben", "Eve"), ("Eve", "Gus")]);

var ancestors = family.LowestCommonAncestors("Ada", [("Dan", "Gus"), ("Gus", "Cleo")]);
ancestors.TryGetAncestor("Dan", "Gus", out var nearest);
Console.WriteLine(nearest); // Ben
ancestors.TryGetAncestor(1, out var second);
Console.WriteLine(second); // Ada
```

The pass takes `O(V + E + P · α(V))` time for `P` pairs and `O(V + P)` memory, and is iterative, so a path of a million vertices does not overflow the stack.

## Cut vertices, bridges and Eulerian paths

Cut vertices and bridges come from Tarjan's low-link search, in one pass without recursion. Parallel edges are handled: two edges between the same vertices are never bridges, because each one backs up the other.

An Eulerian path uses every edge exactly once; an Eulerian circuit is one that ends where it started. A graph has a circuit when every vertex has an even degree and all vertices with edges are connected, and a path when they are connected and at most two vertices have an odd degree. Isolated vertices are ignored. `EulerianTraversal` builds the path with Hierholzer's algorithm, starting at the first odd-degree vertex when there are two. When no path exists, both flags are `false` and the paths are empty. A graph without edges trivially has a circuit of length 0: `VertexPath` holds its first vertex and `EdgePath` is empty.

On a directed graph the walk must follow the arrows. It has a circuit when every vertex has as many incoming as outgoing edges and the vertices with edges are connected, and a trail when, in addition, one vertex has one outgoing edge too many, where the trail starts, and one vertex one incoming edge too many, where it ends. A self-loop counts once in each direction. Otherwise the same rules apply: the circuit starts at the first vertex with an edge, edges are taken in insertion order, and the methods have the same names and result type as on undirected graphs.

```csharp
using Net.Code.Graph;

var oneWay = Graph.CreateDirected<string>([("A", "B"), ("B", "C"), ("C", "A"), ("A", "C")]);
var tour = oneWay.EulerianTraversal();
Console.WriteLine($"{tour.HasEulerianPath}, {tour.HasEulerianCircuit}"); // True, False
Console.WriteLine(string.Join(" -> ", tour.VertexPath)); // A -> B -> C -> A -> C
```

When one walk is not enough, `EulerianTrailCover()` finds the fewest that together use every edge exactly once. A connected undirected graph needs one trail for every two vertices of odd degree, and a directed one a trail for every outgoing edge that some vertex has too many. Every trail has its `Vertices`, its `Edges` and `IsCircuit`. This plans the rounds of a gritting lorry or a plotter that should lift its pen as seldom as possible; `graph run trail-cover` prints them.

```csharp
using Net.Code.Graph;

var village = Graph.CreateUndirected<string>([("Church", "Mill"), ("Church", "School"), ("Church", "Bridge")]);

Console.WriteLine(village.HasEulerianPath()); // False
Console.WriteLine(village.EulerianTrailCover().TrailCount); // 2
```

## Two sides: the bipartite test

`Bipartition()` splits the vertices of an undirected graph into two sides with every edge between them, or finds a cycle of odd length, which proves that no such split exists. The first vertex of each connected component goes to `Left`, and both sides list their vertices in insertion order. When the graph is not bipartite, `Left` and `Right` are empty and `OddCycle` holds the vertices of one odd cycle in order; a self-loop is an odd cycle of one vertex. [Checking results](CHECKING_RESULTS.md#an-odd-cycle-two-sides-or-not) has an example.

## Checking the results

`TopologicalSortResult`, `ConnectedComponentsResult` and `BipartitionResult` have a `Verify` method that checks the result against a graph: that every edge goes forward in the order, or that `Cycle` is a cycle of the graph; that the components partition the vertices and are connected and maximal, with `ComponentKind.Weak` or `Strong` on a directed graph; and that every edge joins the two sides, or that `OddCycle` is an odd cycle. [Checking results](CHECKING_RESULTS.md) explains what each check proves.

## Complexity

Every method on this page runs in `O(|V| + |E|)` time and memory, except the transitive closure and reduction. They keep one bit for every pair of components or vertices, so they take `O(V · E / 64)` time plus the size of the result, and `O(V² / 8)` bytes of memory; both accept a `CancellationToken`.

## See also

- [Traversal](https://co-creative.github.io/netgraph/TRAVERSAL.md)
- [Measurements](https://co-creative.github.io/netgraph/MEASUREMENTS.md) for connectivity numbers
- [Checking results](CHECKING_RESULTS.md)
- Graph theory: [walks, paths and cycles](https://co-creative.github.io/netgraph/graph-theory/walks-paths-and-cycles.md) and [cut vertices, bridges and matchings](https://co-creative.github.io/netgraph/graph-theory/weak-points-and-matchings.md)
