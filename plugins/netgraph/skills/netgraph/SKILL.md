---
name: netgraph
description: "Use when writing, reviewing or fixing C# code that builds a graph or needs a graph algorithm in a project that uses Net.Code.Graph: Graph.CreateDirected, Graph.CreateUndirected, IEdge, ShortestPath, TopologicalSort, components, spanning trees, maximum flow or Search over a neighbour function, or when porting from QuikGraph. Gives the call for each task, the rules to follow, and the fix for each error."
---

<!-- Generated from docs/FOR_AGENTS.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# For agents

How to answer a graph question with Net.Code.Graph: the call for each task, the rules to follow, and the fix for each error.

This page is for coding agents, and for people who review their code. The tests of the library compile every C# example on it and run them. When the graph is data, such as a file or the output of a command, call the `graph` tool instead of writing C#; [Using the graph command from an agent](https://co-creative.github.io/netgraph/AI_AGENTS.md) explains how, and offers a skill file, and [The graph MCP server](https://co-creative.github.io/netgraph/MCP.md) gives an agent the same commands without a shell.

## The call for each task

Everything is an extension method or a type in the namespace `Net.Code.Graph`.

| Task | Call |
|---|---|
| Build a graph | `Graph.CreateDirected<T>([ (a, b), ... ])` or `Graph.CreateUndirected<T>(...)`; declare an edge type implementing `IEdge<T>` to carry weights. See [How graphs work](https://co-creative.github.io/netgraph/GRAPH_MODEL.md). |
| Cheapest route | `graph.ShortestPath(source, target, edge => edge.Weight)`: a path, or `null`. Without a selector every edge counts 1. |
| Negative weights | `graph.BellmanFord(source, weight)`. See [Shortest paths](https://co-creative.github.io/netgraph/SHORTEST_PATHS.md). |
| Order of dependencies, and cycles | `graph.TopologicalSort()`: `HasCycle` and `Order`. |
| Connected groups | `graph.WeaklyConnectedComponents()`; see [Structure](https://co-creative.github.io/netgraph/STRUCTURE_ANALYSIS.md) for strongly connected components, cut vertices and bridges. |
| Cheapest way to connect everything | `graph.KruskalMinimumSpanningForest(weight)` or `PrimMinimumSpanningForest(weight)`. |
| Most that can flow from one place to another | `graph.EdmondsKarpMaxFlow(source, sink, capacity)`. |
| Search a graph that is too large to build | `Search.BreadthFirst`, `Search.Dijkstra` and `Search.AStar`. See [Implicit search](https://co-creative.github.io/netgraph/IMPLICIT_SEARCH.md). |
| Read and write files | See [Reading and writing files](https://co-creative.github.io/netgraph/FILES.md). |

Every other algorithm is listed in the [algorithm catalog](https://co-creative.github.io/netgraph/ALGORITHMS.md), with its cost.

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<int, Road>([new(1, 2, 1), new(2, 3, 2), new(1, 3, 10)]);

var path = graph.ShortestPath(1, 3, road => road.Weight);
Console.WriteLine(path!.Cost); // 3

var order = graph.TopologicalSort();
Console.WriteLine(order.HasCycle); // False

readonly record struct Road(int Source, int Target, double Weight) : IEdge<int>;
```

## Run the graph command

When `graph` is not installed, run it from its package. This needs the .NET 11 SDK or later, and installs nothing:

```bash
dotnet dnx Net.Code.Graph.Tool@1.2.1 --yes -- questions
```

What follows `--` is what follows `graph` in every command of the documentation.

## Rules

1. **Use the library's algorithms.** Do not write your own breadth-first search or Dijkstra: cycles, unreachable vertices, parallel edges and negative weights are handled and tested here.
2. **Check for `null` and for cycles.** A path to an unreachable vertex is `null`, and a graph with a cycle has no topological order.
3. **Use `BellmanFord` for negative weights**, not Dijkstra.
4. **Verify what matters.** Results have `Verify` methods that check the answer against the graph with a checker that shares no code with the algorithm ([Checking results](https://co-creative.github.io/netgraph/CHECKING_RESULTS.md)).
5. **Do not port QuikGraph code by name.** [Coming from QuikGraph](https://co-creative.github.io/netgraph/COMING_FROM_QUIKGRAPH.md) maps its types and methods.

## Errors and their fixes

| Error | Fix |
|---|---|
| `ArgumentException` on `source`, `start`, `target` or `goal` | The vertex is not in the graph. Check the value, or add the vertex; a vertex without edges must be added on its own. |
| `ArgumentOutOfRangeException` on `weight`: weights must be non-negative | Use `BellmanFord`, which takes negative weights. |
| `ArgumentOutOfRangeException` on a weight or capacity: must be finite | The selector returns `NaN` or an infinity. Leave the edge out instead of giving it an infinite cost. |
| `OverflowException` from a shortest path | A path cost does not fit in the weight type. Select a wider type, such as `long` or `decimal`. |
| `InvalidOperationException`: requires an acyclic directed graph | The graph has a cycle. Test with `TopologicalSort().HasCycle`, and use `ShortestPath` or `BellmanFord` for a graph with cycles. |
| `InvalidOperationException`: greedy coloring and self-loops | A vertex with an edge to itself has no valid color. Remove the self-loops first. |
| `FormatException` when reading a file | The text is not valid in its format; the message names what is wrong. See [Reading and writing files](https://co-creative.github.io/netgraph/FILES.md). |
| `NotSupportedException` when reading a file | The format is unknown, or the file uses a feature outside the supported subset, such as hyperedges. |

## Text for agents

The site publishes every page as Markdown next to its HTML, an index in `llms.txt` and every page in one file, `llms-full.txt`, both at the root of the site.
