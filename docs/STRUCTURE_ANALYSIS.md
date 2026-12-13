# Structure

These methods describe how a graph is put together. On a directed graph they find a topological order and the weakly and strongly connected components. On an undirected graph they find the connected components, the cut vertices and bridges whose loss splits the graph, and Eulerian paths, which use every edge exactly once.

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
| `TopologicalSort()` | directed | `TopologicalSortResult<TVertex>`: `Order`, `HasCycle`, `CycleVertices`. |
| `WeaklyConnectedComponents()` | directed | `ConnectedComponentsResult<TVertex>`: groups of vertices joined when edge directions are ignored. |
| `StronglyConnectedComponents()` | directed | `ConnectedComponentsResult<TVertex>`: groups in which every vertex reaches every other along the arrows. |
| `ConnectedComponents()` | undirected | `ConnectedComponentsResult<TVertex>`: groups of vertices joined by a path. |
| `ArticulationPoints()` | undirected | `IReadOnlyList<TVertex>`: the cut vertices. |
| `Bridges()` | undirected | `IReadOnlyList<TEdge>`: the edges whose removal disconnects their endpoints. |
| `AnalyzeConnectivity()` | undirected | `UndirectedConnectivityResult<TVertex, TEdge>`: `ArticulationPoints` and `Bridges` from one search. |
| `EulerianTraversal()` | undirected | `EulerianTraversalResult<TVertex, TEdge>`: `HasEulerianPath`, `HasEulerianCircuit`, `VertexPath`, `EdgePath`. |
| `HasEulerianPath()`, `HasEulerianCircuit()` | undirected | `bool`. |

`ConnectedComponentsResult` lists `Components` and their `ComponentCount`, and finds the component of a vertex with `GetComponentIndex(vertex)` or `TryGetComponentIndex(vertex, out index)`.

`ConnectedComponents()` on an undirected graph returns the same result type. Components are listed in the order of their first vertex, and the vertices of a component in breadth-first order from it.

## Topological order

`TopologicalSort` uses Kahn's algorithm. It starts with the vertices that have no incoming edge, in the order they were added, and places a vertex as soon as everything that points to it has been placed. On a directed acyclic graph (DAG), `HasCycle` is `false` and `Order` holds every vertex once, with every edge pointing forward.

A graph with a cycle has no topological order. Then `HasCycle` is `true`, `Order` holds the vertices that could be placed, and `CycleVertices` holds the rest: the vertices on a cycle and every vertex that waits for one. The method does not throw. In the graph `E -> A -> B`, `B <-> C`, `C -> D`, `Order` is `E, A` and `CycleVertices` is `B, C, D`. To find only the vertices that form the cycles, take the strongly connected components with more than one vertex, plus any vertex with an edge to itself.

## Components

Weak components treat every edge as two-way; strong components use Kosaraju's algorithm. A vertex with no edges is a component of its own. A strongly connected component with more than one vertex always contains a cycle, and every directed cycle lies inside one component. A self-loop is a cycle in a component of one vertex. Both methods visit vertices in the order they were added and edges in insertion order, so the result is the same on every run.

## Cut vertices, bridges and Eulerian paths

Cut vertices and bridges come from Tarjan's low-link search, in one pass without recursion. Parallel edges are handled: two edges between the same vertices are never bridges, because each one backs up the other.

An Eulerian path uses every edge exactly once; an Eulerian circuit is one that ends where it started. A graph has a circuit when every vertex has an even degree and all vertices with edges are connected, and a path when they are connected and at most two vertices have an odd degree. Isolated vertices are ignored. `EulerianTraversal` builds the path with Hierholzer's algorithm, starting at the first odd-degree vertex when there are two. When no path exists, both flags are `false` and the paths are empty. A graph without edges trivially has a circuit of length 0: `VertexPath` holds its first vertex and `EdgePath` is empty.

## Complexity

Every method on this page runs in `O(|V| + |E|)` time and memory.

## See also

- [Traversal](TRAVERSAL.md)
- [Measurements](MEASUREMENTS.md) for connectivity numbers
- Graph theory: [walks, paths and cycles](graph-theory/walks-paths-and-cycles.md) and [cut vertices, bridges and matchings](graph-theory/weak-points-and-matchings.md)
