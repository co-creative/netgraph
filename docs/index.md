---
title: Net.Code.Graph
---

Net.Code.Graph is a graph library for modern .NET. You describe a graph in a few lines and ask it questions in one call: the cheapest route between two depots, which services fail when one goes down, the order in which to build a set of projects. Next to the library sits `graph`, a command-line tool that reads GraphML, DOT and GML files and can inspect them, convert them, run algorithms on them and show them as an interactive page in your browser.

This site has two halves. If graphs are new to you, start with the graph theory introduction: it explains each concept from a concrete business question and solves that question with the library and the CLI. If you already know what a shortest path or a strongly connected component is, go straight to the library documentation.

## Install

The library is on NuGet. Add it to a project with:

```bash
dotnet add package Net.Code.Graph --prerelease
```

The `graph` tool is a .NET global tool and needs the .NET 11 SDK. The install scripts check for the SDK, then install the tool or update it if it is already there.

```powershell
# Windows (PowerShell)
irm https://jhgbrt.github.io/graph/install.ps1 | iex
```

```bash
# Linux and macOS
curl -fsSL https://jhgbrt.github.io/graph/install.sh | bash
```

The scripts run one command, which you can also run yourself:

```bash
dotnet tool install --global Net.Code.Graph.Tool --prerelease
```

Net.Code.Graph is 0.x alpha software, so every package is a prerelease and the API can still change between versions.

| Package | What it contains |
|---|---|
| [Net.Code.Graph](https://www.nuget.org/packages/Net.Code.Graph) | Graph types, algorithms and GraphML reading and writing. |
| [Net.Code.Graph.Visualization](https://www.nuget.org/packages/Net.Code.Graph.Visualization) | The interactive HTML graph view, for applications that show their own graphs. |
| [Net.Code.Graph.Graphviz](https://www.nuget.org/packages/Net.Code.Graph.Graphviz) | Writing graphs as Graphviz DOT. |
| [Net.Code.Graph.Msagl](https://www.nuget.org/packages/Net.Code.Graph.Msagl) | A bridge to Microsoft Automatic Graph Layout (MSAGL). |
| [Net.Code.Graph.Tool](https://www.nuget.org/packages/Net.Code.Graph.Tool) | The `graph` command-line tool. |

## A first graph

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

var roads = Graph.CreateDirected<string, Road>(
[
    new("depot", "north", 4),
    new("depot", "east", 2),
    new("east", "north", 1),
    new("north", "harbour", 5),
]);

var route = roads.ShortestPath("depot", "harbour", road => road.Km);
// depot -> east -> north -> harbour (cost 8)

record Road(string Source, string Target, int Km) : IEdge<string>;
```

Every algorithm is an extension method that `using Net.Code.Graph;` brings into scope. Weights can be any numeric type, and their type decides the type of the answer. Results are plain objects: a path is a list of vertices that also carries its edges and its cost. Continue with the [Quickstart](QUICKSTART.md).

## Try it in your browser

The [playground](playground/) runs Net.Code.Graph in your browser through Blazor WebAssembly. Pick one of the graph theory samples or type your own graph in DOT, GML or GraphML, and the page draws it, finds the shortest path between any two vertices and shows the C# that builds the same graph. Nothing is installed and nothing leaves your machine.

## See your graph

```bash
graph view services.dot
```

`graph view` opens any GraphML, DOT or GML file as an interactive page. Click a vertex to watch a wave run through its shortest paths, click another to see the route between them, and switch views to see components, cycles, PageRank, weak points, layers, the spanning tree or a coloring. The page is one offline HTML file, computed by this library. [Visualization](VISUALIZATION.md) describes every view and option.

![Route between two services in graph view](images/graph-view-route.png)

## Learn graph theory

The [graph theory introduction](graph-theory/README.md) is a course in eleven chapters. Each chapter opens with a question a business would ask, explains the concept behind it, shows how to model it with Net.Code.Graph and answers the question in code and on the command line, using small DOT files you can edit and rerun.

1. [Core Concepts](graph-theory/01-core-concepts.md)
2. [Modeling Graphs in .NET](graph-theory/02-modeling-graphs-in-net-code-graph.md)
3. [Traversal and Reachability](graph-theory/03-traversal-and-reachability.md)
4. [Shortest Paths](graph-theory/04-shortest-paths.md)
5. [CLI Practice Lab](graph-theory/05-cli-practice-lab.md)
6. [Types of Graphs](graph-theory/06-types-of-graphs.md)
7. [Graph Representations](graph-theory/07-graph-representations.md)
8. [Walks, Paths, and Cycles](graph-theory/08-walks-paths-and-cycles.md)
9. [Graph Measurements and Connectivity](graph-theory/09-graph-measurements-and-connectivity.md)
10. [Cut Vertices, Bridges, and Matching](graph-theory/10-cut-vertices-bridges-and-matchings.md)
11. [Advanced Concepts and Algorithm Roadmap](graph-theory/11-advanced-concepts-and-algorithm-roadmap.md)

## Use the library

The [Quickstart](QUICKSTART.md) builds a graph and runs the common algorithms in a few minutes. The reference pages then cover each area in depth: [traversal](TRAVERSAL.md), [shortest paths](SHORTEST_PATHS.md), [implicit search](IMPLICIT_SEARCH.md) over graphs you never build, [structure analysis](STRUCTURE_ANALYSIS.md), [minimum spanning trees](MINIMUM_SPANNING_TREES.md) and [maximum flow and minimum cut](MAX_FLOW_MIN_CUT.md). For files and tools, see the [graph CLI](GRAPH_CLI.md), [GraphML](GRAPHML.md) and [Graphviz DOT](GRAPHVIZ.md). The [documentation index](README.md) lists every page, the [acronym glossary](ACRONYMS.md) expands the abbreviations, and [graph libraries in other languages](LIBRARY_LANDSCAPE.md) compares this design with others.

## Performance

On a 100,000-vertex graph with 400,000 edges, breadth-first search runs 13 times faster than QuikGraph 2.5.0, Dijkstra 8 times faster, strongly connected components 9.8 times faster and Prim's minimum spanning tree 3.9 times faster, while allocating a fraction of the memory. Building the graph is 1.8 times faster but allocates more. [Performance](PERFORMANCE.md) has every number, the method and the known gaps; the BenchmarkDotNet reports are in [the benchmarks folder](https://github.com/jhgbrt/graph/tree/master/docs/benchmarks).

## Source and changes

The source is on [GitHub](https://github.com/jhgbrt/graph) under the MIT license. Every change in behaviour is recorded in [the decision records](https://github.com/jhgbrt/graph/tree/master/docs/decisions).
