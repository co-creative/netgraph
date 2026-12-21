# Net.Code.Graph

A graph library for .NET 11. You describe a graph in a few lines and ask it questions in one call, and it answers several times faster than QuikGraph on the workloads we measure.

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

## See your graph

```bash
graph view services.dot
```

`graph view` opens any GraphML, DOT, GML or JSON Graph Format file, or an edge list, as an interactive page. Click a vertex to watch a wave run through its shortest paths, click another to see the route between them, and switch views to see components, cycles, PageRank, weak points, layers, the spanning tree, a coloring or communities. The page is one offline HTML file, computed by this library. See [Visualization](docs/VISUALIZATION.md). To draw graphs in your own application, the `Net.Code.Graph.Msagl` package computes layouts with Microsoft Automatic Graph Layout and writes SVG; see [Layout with MSAGL](docs/MSAGL.md).

![Route between two services in graph view](docs/images/graph-view-route.png)

## Performance

On a 100,000-vertex graph with 400,000 edges, breadth-first search runs 13 times faster than QuikGraph 2.5.0, Dijkstra 8 times faster, strongly connected components 9.8 times faster and Prim's minimum spanning tree 3.9 times faster, while allocating a fraction of the memory. Building the graph is 2.7 times faster and allocates 0.76 times as much. [Performance](docs/PERFORMANCE.md) has every number, the method and the known gaps; the BenchmarkDotNet reports are in [`docs/benchmarks/`](docs/benchmarks/).

## Documentation

The documentation is published at https://co-creative.github.io/netgraph/, with install instructions for the library and the `graph` tool.

- [Quickstart](docs/QUICKSTART.md)
- [Documentation index](docs/README.md)
- [Shortest paths](docs/SHORTEST_PATHS.md), [traversal](docs/TRAVERSAL.md), [implicit search](docs/IMPLICIT_SEARCH.md)
- [Structure analysis](docs/STRUCTURE_ANALYSIS.md), [minimum spanning trees](docs/MINIMUM_SPANNING_TREES.md), [max flow and min cut](docs/MAX_FLOW_MIN_CUT.md)
- [Graph theory tutorial](docs/graph-theory/README.md)
- [Graph CLI](docs/GRAPH_CLI.md), [Reading and writing files](docs/FILES.md)

## Build and test

The library targets .NET 11.

```bash
dotnet build
dotnet test
```

Net.Code.Graph follows semantic versioning from 1.0.0 on: breaking changes to the public API come only with a new major version. The [release notes](docs/RELEASE_NOTES.md) list what each version changes.
