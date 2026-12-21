# Types of graphs

Graphs come in kinds: directed or undirected, weighted or not, with or without cycles, one-sided or two-sided. Each algorithm relies on some of these properties. Run it on a graph without them and it returns an answer that looks plausible and is wrong, such as a build order for a graph with a cycle, or a matching for a graph that is not two-sided.

## Types as promises about structure

A graph's type is a promise about its structure, and every algorithm relies on some of those promises. Most real graphs are several of the types below at once.

A directed graph has edges with a direction, for one-way relations such as dependencies, flows and links between web pages; an undirected graph has symmetric edges, for relations such as roads, cables and friendships. A weighted graph gives every edge a number, such as a cost, a distance or a capacity. A simple graph has no loops (edges from a vertex to itself) and at most one edge between two vertices; a multigraph allows several.

A complete graph has an edge between every pair of vertices; the complete graph on `n` vertices, written `Kₙ`, has `n(n − 1)/2` edges and is as dense as a simple graph can be. A bipartite graph splits its vertices into two sides so that every edge runs between the sides, never within one: people and shifts, suppliers and customers, students and courses. A directed acyclic graph (DAG) is a directed graph without a directed cycle, which is exactly the kind of graph that has a valid order of work, such as a build order. A tree is a connected undirected graph without cycles; it has exactly one path between any two vertices and `|V| − 1` edges.

A coloring gives every vertex a color so that no edge joins two vertices of the same color; the fewer colors it needs, the better. Two colors are enough exactly when the graph is bipartite. The three graphs below are drawn by the graph view's Coloring and Layers views. The complete graph needs four colors, because every vertex touches every other one. The bipartite graph needs only two, one for each side. The DAG is drawn in layers, with every arrow pointing down to a later layer.

```dot live view=coloring height=300
graph CompleteK4 {
  graph [label="Complete graph K4"];

  A -- B;
  A -- C;
  A -- D;
  B -- C;
  B -- D;
  C -- D;
}
```

```dot live view=coloring height=300
graph BipartiteExample {
  graph [label="Bipartite graph with two partitions"];

  U1 [partition="U"];
  U2 [partition="U"];
  U3 [partition="U"];
  V1 [partition="V"];
  V2 [partition="V"];
  V3 [partition="V"];

  U1 -- V1;
  U1 -- V2;
  U2 -- V2;
  U2 -- V3;
  U3 -- V1;
}
```

```dot live view=layers height=340
digraph DependencyDag {
  graph [label="Directed acyclic dependency graph"];

  WebApp -> Api;
  WebApp -> Auth;
  Api -> Domain;
  Auth -> Domain;
  Domain -> Persistence;
}
```

## Checking a graph's type

The kind of graph you create states its type: `CreateDirected` or `CreateUndirected`, with or without a weighted edge type. Other properties, such as being acyclic, complete or bipartite, follow from the edges, so check them rather than assume them. The checks below use two algorithms: `TopologicalSort`, which reports whether a directed graph has a cycle and which a later chapter explains in full ([Walks, paths and cycles](walks-paths-and-cycles.md)), and `Bipartition`, which splits an undirected graph into two sides or finds a cycle of odd length:

```csharp
using Net.Code.Graph;

var k4 = Graph.CreateUndirected<string>([("A", "B"), ("A", "C"), ("A", "D"), ("B", "C"), ("B", "D"), ("C", "D")]);
var n = k4.VertexCount;
Console.WriteLine(k4.EdgeCount == n * (n - 1) / 2); // True

var pipeline = Graph.CreateDirected<string>([("Build", "Test"), ("Test", "Package"), ("Package", "Deploy")]);
Console.WriteLine(pipeline.TopologicalSort().HasCycle); // False

var sides = Graph.CreateUndirected<string>([("U1", "V1"), ("U1", "V2"), ("U2", "V2"), ("U2", "V3"), ("U3", "V1")]);
Console.WriteLine(sides.Bipartition().IsBipartite); // True
```

Both answers come with proof. Two sides with every edge between them show that a graph is bipartite, and a cycle of odd length shows that it is not: going around it, the sides would have to alternate an odd number of times and come back wrong. A coloring with two colors also proves that a graph is bipartite, but a greedy coloring that needs more colors does not prove the opposite, because greedy coloring is not always optimal. [Checking results](../CHECKING_RESULTS.md) shows how to verify such answers.

## Choosing the algorithm family

Classify the workload by checking its properties, then pick the algorithm family that relies on them: a DAG gets a topological order, a bipartite graph gets a matching, a weighted undirected graph gets a minimum spanning tree. The `graph` tool checks the same properties on files; download [types-complete-k4.dot](dot/types-complete-k4.dot), [types-bipartite.dot](dot/types-bipartite.dot) and [dependency-dag.dot](dot/dependency-dag.dot):

```bash
graph inspect --input types-complete-k4.dot
graph run bipartite --input types-bipartite.dot
graph run topological-sort --input dependency-dag.dot
```

## Try it

Open the [bipartite graph in the playground](https://co-creative.github.io/netgraph/playground/?sample=types-bipartite&ask=coloring) and add an edge within one side, such as `U1 -- U2;`. The coloring now needs three colors: `U1`, `U2` and `V2` form a triangle, and a triangle can never be split into two sides. Then open the [dependency graph](https://co-creative.github.io/netgraph/playground/?sample=dependency-dag&ask=order), add `Persistence -> WebApp;`, and watch the topological order turn into a cycle report.
