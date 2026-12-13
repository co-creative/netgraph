# Generators

`GraphGenerators` builds standard graphs in one call: paths, cycles, complete graphs, stars, grids, complete bipartite graphs and balanced trees, and random graphs after the Erdős–Rényi, Barabási–Albert and Watts–Strogatz models. Use them to try an algorithm on a graph of known shape, to write tests whose expected answer follows from the shape, and to run benchmarks on the same graph every time.

```csharp
using Net.Code.Graph;

var grid = GraphGenerators.Grid(3, 4);
Console.WriteLine($"{grid.VertexCount} vertices, {grid.EdgeCount} edges"); // 12 vertices, 17 edges
Console.WriteLine($"corner {grid.Degree(0)}, inside {grid.Degree(5)}"); // corner 2, inside 4

var random = GraphGenerators.ErdosRenyi(6, 0.4, seed: 1);
Console.WriteLine(string.Join(" ", random.Edges)); // (0, 1) (0, 2) (0, 3) (0, 4) (3, 4) (1, 5) (2, 5)
```

Every generator numbers its vertices `0` to `n − 1` and adds them in that order, so a vertex without edges is still in the graph. The edges are `Edge<int>` values. The undirected families return `UndirectedGraph<int, Edge<int>>` and the directed ones `DirectedAdjacencyGraph<int, Edge<int>>`, both sized for their vertices and edges up front. The graphs are simple: no edge joins a vertex to itself, and no two edges join the same two vertices. To use your own vertex or edge type, copy the edges into a graph of that type, for example with `Graph.CreateUndirected<City, Road>(generated.Edges.Select(...))`.

## Standard graphs

These generators take only sizes, and always return the same graph for the same sizes. `n` is the number of vertices.

| Method | Graph | Edges | Time |
|---|---|---|---|
| `Path(n)`, `DirectedPath(n)` | `0 – 1 – … – n − 1` | `n − 1` | `O(n)` |
| `Cycle(n)`, `DirectedCycle(n)` | a path closed back to `0`; `n ≥ 3` undirected, `n ≥ 2` directed | `n` | `O(n)` |
| `Complete(n)` | every pair of vertices joined | `n(n − 1)/2` | `O(n²)` |
| `Star(n)` | vertex `0` joined to each of the `n − 1` others | `n − 1` | `O(n)` |
| `Grid(rows, columns)` | the vertex in row `r` and column `c` is `r · columns + c`, joined to its right and lower neighbors | `rows(columns − 1) + columns(rows − 1)` | `O(rows · columns)` |
| `CompleteBipartite(left, right)` | vertices `0` to `left − 1` each joined to every vertex from `left` on | `left · right` | `O(left · right)` |
| `BalancedTree(branching, height)` | root `0`; the children of `i` are `i · branching + 1` to `i · branching + branching` | `n − 1` | `O(n)` |

The structure of each graph fixes many answers in advance, which makes these graphs good test cases. Every vertex of a cycle has degree 2, a grid's corners have degree 2 and its inner vertices degree 4, the diameter of a path is `n − 1`, a tree has exactly one path between any two vertices, and a complete graph on `n` vertices has vertex connectivity `n − 1`. A complete bipartite graph needs two colors, and its maximum matching has `min(left, right)` edges.

## Random graphs

A random generator takes a seed as its last argument. With a seed, the graph is the same on every run and on every machine, so a test or a benchmark that uses it is repeatable; without one, every call gives a different graph. Two different seeds give two unrelated graphs. The time each generator takes is proportional to the size of the graph it builds, where `e` is the number of edges.

| Method | Model | Edges | Time |
|---|---|---|---|
| `ErdosRenyi(n, p, seed)` | each pair of vertices joined with probability `p` | `p · n(n − 1)/2` on average | `O(n + e)` |
| `RandomDirected(n, p, seed)` | each ordered pair with probability `p` | `p · n(n − 1)` on average | `O(n + e)` |
| `RandomDag(n, p, seed)` | each pair with probability `p`, from the lower to the higher vertex | `p · n(n − 1)/2` on average | `O(n + e)` |
| `BarabasiAlbert(n, m, seed)` | each new vertex joins `m` vertices, preferring those with many edges | exactly `m(n − m)` | `O(n · m)` |
| `WattsStrogatz(n, k, β, seed)` | a ring of `k` near neighbors per vertex, each edge moved with probability `β` | exactly `n · k/2` | `O(n · k)` |

The Erdős–Rényi model, written `G(n, p)`, decides each pair of vertices independently with the same probability. Its graphs have no structure beyond their density, which makes them the usual baseline: the degrees cluster around `p(n − 1)`, and once `p` passes `ln(n)/n` the graph is almost surely connected. The generator does not try every pair; it jumps from one edge straight to the next over a geometrically distributed gap (the method of Batagelj and Brandes), so a sparse graph with a million vertices takes as long as its edges, not as long as its 5 · 10¹¹ pairs. `RandomDirected` is the same model on ordered pairs. `RandomDag` keeps only the edges from a lower to a higher vertex, so it always returns a directed acyclic graph (DAG) with `0, 1, …, n − 1` as a topological order.

```csharp
using Net.Code.Graph;

var dag = GraphGenerators.RandomDag(1000, 0.01, seed: 7);
Console.WriteLine(dag.TopologicalSort().HasCycle); // False

var network = GraphGenerators.BarabasiAlbert(1000, 2, seed: 7);
Console.WriteLine(network.EdgeCount); // 1996
Console.WriteLine(network.Degrees().Values.Max()); // 64

var smallWorld = GraphGenerators.WattsStrogatz(1000, 4, 0.1, seed: 7);
Console.WriteLine(smallWorld.EdgeCount); // 2000
```

The Barabási–Albert model grows a graph by preferential attachment. It starts with a star of `m + 1` vertices, and each later vertex joins `m` distinct earlier ones, each chosen with a probability proportional to its degree. Vertices that already have many edges get more, so a few early vertices become hubs while most keep a degree close to `m`: the degrees follow a power law, as in many citation, web and social networks. The graph is always connected, and has exactly `m(n − m)` edges. It needs `1 ≤ m < n`.

The Watts–Strogatz model starts from a ring lattice, in which every vertex is joined to its `k` nearest vertices around the ring, `k/2` on each side, and then moves each edge with probability `β`: the edge keeps one end and gets a new end chosen uniformly from the vertices it does not yet touch. With `β = 0` the graph is the ring lattice itself, with long paths between distant vertices; a small `β` adds a few shortcuts that make the paths short while most neighbors stay neighbors, the "small world" of the model. The number of edges stays `n · k/2`. `k` must be even and less than `n`.

## Arguments

A size below its minimum, such as a negative count or a cycle of fewer than three vertices, throws `ArgumentOutOfRangeException`, as does a probability outside 0 to 1 or `NaN`, an odd `k`, or a graph with more vertices or edges than an array can hold; for the Erdős–Rényi generators and `RandomDag`, that is the expected number of edges. The exception names the parameter.

## On the command line

`graph generate` writes the same graphs as DOT, to a file with `--output` or to the console without it. The options are named after the parameters, and the random families take `--seed`. [The graph tool](GRAPH_CLI.md#generate) lists every family.

```bash
graph generate grid --rows 3 --columns 4 --output grid.dot
graph generate erdos-renyi --vertices 50 --probability 0.1 --seed 7 --output random.dot
graph generate barabasi-albert --vertices 200 --edges-per-vertex 2 --seed 7 --output network.dot
graph view network.dot
```

## See also

- [How graphs work](GRAPH_MODEL.md) for the graph types that the generators return
- [Measurements](MEASUREMENTS.md) and [Ranking](RANKING.md) to look at the degrees, distances and hubs of a generated graph
