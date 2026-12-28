# Net.Code.Graph

[![CI](https://github.com/co-creative/netgraph/actions/workflows/ci.yml/badge.svg)](https://github.com/co-creative/netgraph/actions/workflows/ci.yml)
[![Docs](https://github.com/co-creative/netgraph/actions/workflows/pages.yml/badge.svg)](https://co-creative.github.io/netgraph/)
[![NuGet](https://img.shields.io/nuget/v/Net.Code.Graph.svg)](https://www.nuget.org/packages/Net.Code.Graph)
[![Downloads](https://img.shields.io/nuget/dt/Net.Code.Graph.svg)](https://www.nuget.org/packages/Net.Code.Graph)

A graph library for .NET 11. You describe a graph in a few lines and ask it questions in one call, and it answers several times faster than QuikGraph on the workloads we measure.

## Install

The library and the `graph` command need the .NET 11 SDK:

```sh
dotnet add package Net.Code.Graph              # the library
dotnet tool install -g Net.Code.Graph.Tool     # the graph command
```

## Example

```csharp
using Net.Code.Graph;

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

Every algorithm is an extension method that `using Net.Code.Graph;` brings into scope. Shortest paths and spanning trees take weights of any numeric type, such as `int`, `double` or `decimal`, and answer in that type; flow and distance measurements use `double`. Results are plain objects: a path is a list of vertices that also carries its edges and its cost. Graphs you never build can be searched too, with `Search.BreadthFirst`, `Search.Dijkstra` and `Search.AStar` over a neighbour function.

### See your graph

```bash
graph view services.dot
```

`graph view` opens any GraphML, DOT, GML or JSON Graph Format file, or an edge list, as an interactive page. Click a vertex to watch a wave run through its shortest paths, click another to see the route between them, and switch views to see components, cycles, PageRank, weak points, layers, the spanning tree, a coloring or communities. The page is one offline HTML file, computed by this library. See [Visualization](docs/VISUALIZATION.md). To draw graphs in your own application, the `Net.Code.Graph.Msagl` package computes layouts with Microsoft Automatic Graph Layout and writes SVG; see [Layout with MSAGL](docs/MSAGL.md).

![Route between two services in graph view](docs/images/graph-view-route.png)

### Performance

On a 100,000-vertex graph with 400,000 edges, breadth-first search runs 13 times faster than QuikGraph 2.5.0, Dijkstra 8 times faster, strongly connected components 9.8 times faster and Prim's minimum spanning tree 3.9 times faster, while allocating a fraction of the memory. Building the graph is 2.7 times faster and allocates 0.76 times as much. [Performance](docs/PERFORMANCE.md) has every number, the method and the known gaps; the BenchmarkDotNet reports are in [`docs/benchmarks/`](docs/benchmarks/).

## Documentation

The documentation is at **[co-creative.github.io/netgraph](https://co-creative.github.io/netgraph/)**, with a [playground](https://co-creative.github.io/netgraph/playground/) that runs in the browser.

- [Quickstart](https://co-creative.github.io/netgraph/QUICKSTART.html): build a graph and run the common algorithms
- [Graph theory course](https://co-creative.github.io/netgraph/graph-theory/index.html): each concept on a small graph
- [Algorithm catalog](https://co-creative.github.io/netgraph/ALGORITHMS.html): every algorithm on one page
- [The graph command](https://co-creative.github.io/netgraph/CLI.html) and [the interactive graph view](https://co-creative.github.io/netgraph/VISUALIZATION.html)
- [Release notes](https://co-creative.github.io/netgraph/RELEASE_NOTES.html)

Net.Code.Graph follows semantic versioning from 1.0.0 on: breaking changes to the public API come only with a new major version.

## For coding agents

The [agent guide](https://co-creative.github.io/netgraph/FOR_AGENTS.html) gives the call for each task and the rules to follow. [llms.txt](https://co-creative.github.io/netgraph/llms.txt) lists every page of the documentation as Markdown. An agent can also [use the `graph` command](https://co-creative.github.io/netgraph/AI_AGENTS.html) with `--json`, or call it through the [MCP server](https://co-creative.github.io/netgraph/MCP.html).

For Claude Code, install the guide as a skill ([other agents](https://co-creative.github.io/netgraph/AGENT_SKILL.html)):

```
/plugin marketplace add co-creative/plugins
/plugin install netgraph@co-creative
```

## Build

You need the .NET SDK that `global.json` names, and the co-creative package feed in `nuget.config` (see `RELEASING.md`, "Setup"). The shared build, site builder, workflows and release come from the co-creative library kit (`kit.json`).

- Build and test: `dotnet test --solution Net.Code.Graph.slnx -c Release`.
- Documentation site with the playground: `dotnet dnx CoCreative.LibraryKit --yes -- site _site`. The build fails on broken links and on pages missing from `docs/site.json`.

## Licence

MIT.
