# Walks, paths and cycles

The release pipeline in this chapter never finishes, because some of its steps wait for each other in a circle. Which dependency can be removed so that every step runs and the pipeline still reaches its last step? Answering that takes the exact meaning of walks, paths and cycles.

## Walks, trails, paths and cycles

A walk is a sequence of vertices in which each one is joined to the next by an edge. A walk may repeat vertices and edges as often as it likes. A trail is a walk that never repeats an edge, and a path is a walk that never repeats a vertex, so every path is a trail and every trail is a walk, but not the other way round. The length of each is the number of edges it uses, not the number of vertices.

A cycle is a walk that ends where it started and repeats no edge and no other vertex on the way. In a directed graph it must follow the arrows, so the two edges `A -> B` and `B -> A` already form a cycle. In an undirected graph a cycle cannot go out and back along the same edge, so without self-loops or parallel edges it needs at least three vertices. A graph without directed cycles is a directed acyclic graph (DAG), and only a DAG has a topological order: an order of its vertices in which every edge points forward. On a cycle, every vertex would have to come before the vertex it points to, all the way round, which is impossible. Topological sorting therefore doubles as a cycle detector, and it can say which vertices it could not place: the vertices on a cycle, and every vertex that waits for one of them.

To find all the cycles at once, look at strongly connected components: groups of vertices in which every vertex can reach every other vertex along the arrows. A component with more than one vertex always contains a cycle, and every directed cycle lies inside one component. In the graph below, the Cycles view colors the one component that loops, `A`, `B` and `C`; `D` and `E` are not on any cycle.

```dot live view=cycles height=340
digraph WalksAndCycles {
  graph [label="Walk/path/cycle playground"];

  A -> B [weight=1];
  B -> C [weight=1];
  C -> A [weight=1];
  C -> D [weight=2];
  D -> E [weight=1];
}
```

## The pipeline as a graph

The pipeline steps are vertices and "must run before" is the edge. A cycle in that graph is a set of steps that each wait for another step in the set:

```csharp
using Net.Code.Graph;

var pipeline = Graph.CreateDirected<string>([("A", "B"), ("B", "C"), ("C", "A"), ("C", "D"), ("D", "E")]);

var order = pipeline.TopologicalSort();
Console.WriteLine(order.HasCycle); // True
Console.WriteLine(string.Join(", ", order.CycleVertices.Order())); // A, B, C, D, E
```

The sort could not place any of the five steps: `A`, `B` and `C` wait for each other, and `D` and `E` wait for `C`. To tell the loop apart from the steps that are merely stuck behind it, look at the strongly connected components.

## Finding the loop

Find the loop and what lies outside it, then check that the goal is still reachable:

```csharp tab="C#"
using Net.Code.Graph;

var pipeline = Graph.CreateDirected<string>([("A", "B"), ("B", "C"), ("C", "A"), ("C", "D"), ("D", "E")]);

var loops = pipeline.StronglyConnectedComponents().Components.Where(component => component.Count > 1);
foreach (var loop in loops)
{
    Console.WriteLine(string.Join(" -> ", loop.Order())); // A -> B -> C
}

var toProduction = pipeline.ShortestPath("A", "E");
Console.WriteLine(toProduction); // A -> B -> C -> D -> E (cost 4)
```

```bash tab="Command line"
graph run topological-sort --input walks-and-cycles.dot
graph run components --input walks-and-cycles.dot --kind strong
graph run shortest-path --input walks-and-cycles.dot --source A --target E
```

The loop is `A`, `B` and `C`, and removing any one of its three edges makes the pipeline schedulable again. Which edge to remove matters, and that answers the question of this chapter. Remove `C -> A` and the route from `A` to `E` survives: the steps run in the order `A`, `B`, `C`, `D`, `E`. Remove `A -> B` or `B -> C` instead and the loop is gone too, but `A` no longer leads to `E`. The commands answer the same questions from [walks-and-cycles.dot](dot/walks-and-cycles.dot).

## Try it

Open the graph in the [playground with the topological order question](https://co-creative.github.io/netgraph/playground/?sample=walks-and-cycles&ask=order) and delete `C -> A [weight=1];`. The cycle report turns into an order, `A -> B -> C -> D -> E`, and the view's Layers view becomes available. Then switch to the [cycles question](https://co-creative.github.io/netgraph/playground/?sample=walks-and-cycles&ask=cycles) and add `E -> D;`: a second, shorter loop appears.
