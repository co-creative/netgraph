---
description: What changed in each version of Net.Code.Graph and the graph tool, newest first, with the behaviour changes to check when you upgrade.
---

# Release notes

## Unreleased

The `graph` tool now parses its command line with System.CommandLine, Microsoft's command-line library, instead of Cocona. Every command, option, default and exit code stays as it was, including 129 for help and for an unknown option. The tool gains shell completion through `dotnet-suggest` and response files, so `graph @args.rsp` runs the command line stored in `args.rsp` ([The graph tool](GRAPH_CLI.md#response-files)).

A few mistakes on the command line that 1.0.0 accepted silently are now errors or read as written. A word that no command or option takes, such as `extra` in `graph run topological-sort --input deps.dot extra`, stops the tool with exit code 1, where 1.0.0 ignored it. `--json false` and other flags followed by `false` now turn the flag off, where 1.0.0 turned it on and ignored the word. Error messages and the layout of the help follow System.CommandLine, and `graph --version` prints the version alone.

The JSON output of the `graph` tool is now a versioned, documented contract ([JSON output](GRAPH_CLI.md#json-output)). Every `--json` object starts with `schemaVersion` (1) and `command`, and keeps every field of 1.0.0, so existing scripts keep working; maps are now written with their keys sorted, which changes the order of `mapping` in `run isomorphism`. Each command's output has a JSON Schema, published under `schemas/v1` and printed by the new `graph schema` command. `generate`, `convert`, `render` and `view` accept `--json` too. With `--json`, a failure writes an `error` object with a code, the exit code, the message and a hint for the next step, and parse errors name the line. `--input -` reads the graph from standard input, and `--input-format graphml|dot|gml` names its format. Exit codes are unchanged, except that an argument or state error from the library, which some commands did not catch, now exits with 4 instead of escaping as an unhandled exception.

The documentation is easier for coding agents to read. The site publishes every page as Markdown next to its HTML page, an `llms.txt` index that lists every page with a one-line summary and every sample graph, and `llms-full.txt` with all pages in one file. A new page, [Using Net.Code.Graph with coding agents](AI_AGENTS.md), explains when an agent should call the `graph` tool and when it should write C#, and how to read the JSON output and its errors. It links a skill file that teaches an agent that loop, ready to save in `.claude/skills/` or `.github/skills/`.

## 1.0.0

1.0.0 is the first stable version. From here on the public API follows semantic versioning: a change that breaks code compiled against 1.x needs a new major version. The conventions fixed for 1.0, such as cancellation tokens on long-running algorithms, seeds on randomized ones and results that do not depend on parallelism, are in a [decision record](../dev/decisions/0008-conventions-for-1.0.md). Four packages are published: `Net.Code.Graph`, `Net.Code.Graph.Visualization`, the new `Net.Code.Graph.Msagl`, and the `graph` tool `Net.Code.Graph.Tool`; none needs `--prerelease` any more. The changes since 0.1.0-alpha.2 follow.

The library reads and writes GraphML, DOT and GML. `GraphReader.Read` detects the format and returns a `GraphDocument` with the graph and every attribute of the file; `GraphWriter.Write` writes a document in any of the three formats, and `GmlSerializer` writes your own graph types as GML. The DOT reader now follows the full Graphviz grammar: subgraphs, also as edge ends, default node and edge attributes, `strict` graphs, HTML strings and string concatenation. In GraphML, attributes are named by the `attr.name` of their key. `graph convert --to` accepts `graphml` and `gml` as well as `dot`, and keeps attributes ([Reading and writing files](FILES.md)).

`DotSerializer` and `DotWriteOptions` move from the `Net.Code.Graph.Graphviz` package to the namespace `Net.Code.Graph.Serialization.Dot` in the main package, and `Net.Code.Graph.Graphviz` is no longer published: remove the package reference and change the `using` ([decision record](../dev/decisions/0008-conventions-for-1.0.md)). The DOT and GraphML writers now tell vertices apart with the graph's vertex comparer, and the DOT writer keeps backslashes, so that escape sequences such as `\n` in labels keep their Graphviz meaning.

Views let an algorithm run on another reading of a graph without building a new one: `Reversed()` turns every edge of a directed graph around, `AsUndirected()` reads a directed graph as undirected, and `Subgraph(...)` keeps the vertices and edges that match predicates, or a given set of vertices and the edges between them. Views copy nothing, follow later changes to the graph, and can be combined ([How graphs work](GRAPH_MODEL.md#views)).

All-pairs shortest paths return the same `GraphPath` as the single-source algorithms: `PathBetween` and `TryGetPath` on the result of `FloydWarshall` and `Johnson` give the vertices, the edges and the cost of the path, so parallel edges are told apart. The result type gains the edge type as a parameter, `AllPairsShortestPathResult<TVertex, TEdge, TCost>`; code that wrote the type out needs the extra argument, and code that used `var` compiles unchanged.

`FloydWarshall` and `Johnson` take a `CancellationToken` and split their work over threads on larger graphs: Johnson from 32 vertices, Floyd-Warshall from 128, sizes chosen from a benchmark in [Performance](PERFORMANCE.md#parallel-all-pairs-shortest-paths). The result is the same as a sequential run, bit for bit.

Two new shortest-path methods: `BidirectionalShortestPath` searches from both ends at once, and `KShortestPaths` lists the k cheapest loopless paths between two vertices with Yen's algorithm, on directed and undirected graphs ([Shortest paths](SHORTEST_PATHS.md#alternative-routes-k-shortest-paths)). `graph run k-shortest-paths` prints them, the playground answers "Alternative routes", and `graph run shortest-path --algorithm bidirectional` uses the new search.

`IsIsomorphicTo`, `FindIsomorphism` and `FindSubgraphIsomorphisms` test whether two graphs are the same up to renaming their vertices, and find every place where a pattern occurs as an induced subgraph, with the VF2 algorithm and optional vertex and edge predicates ([Isomorphism](ISOMORPHISM.md)). `graph run isomorphism` compares two files.

Community detection finds groups of vertices that are more connected to each other than to the rest: `Leiden`, `Louvain` and `LabelPropagation` on undirected graphs, with optional weights, a resolution and a seed, and `Modularity` scores any partition ([Communities](COMMUNITIES.md)). `graph run communities` prints them, the graph view has a Communities view, and the playground answers the question.

`GraphGenerators` builds standard graphs (path, cycle, complete, star, grid, complete bipartite, balanced tree) and random ones (Erdős–Rényi, random DAG, Barabási–Albert, Watts–Strogatz); a seed makes a random graph reproducible ([Graph generators](GENERATORS.md)). `graph generate` writes them as DOT.

The new package `Net.Code.Graph.Msagl` lays a graph out with Microsoft Automatic Graph Layout (MSAGL) and reads the layout back into library types: `graph.ComputeLayout()` gives each vertex's position and size and each edge's route, with layered, multidimensional scaling or force-directed layout, and `ToSvg()` draws it. `graph render --layout msagl --format svg` writes an SVG image without Graphviz installed ([MSAGL layout](MSAGL.md)). The earlier adapter interfaces, which were never published, are gone.

Flow, matching, coloring, Eulerian traversal, measurements, ranking and resilience now run on the id-indexed core, like shortest paths and traversal: 2.8 to 25 times faster on the measured graphs, and connectivity resilience 190 times faster, with far less memory ([Performance](PERFORMANCE.md#other-algorithm-families)). Maximum flow, Hopcroft-Karp matching, connectivity, distance measurements, centrality and PageRank take a `CancellationToken`, and distance measurements, centrality and PageRank run in parallel above a measured size, with the same result to the last bit. The minimum cut of a maximum flow now uses the graph's vertex comparer, so it is correct for vertices that are equal without being the same object.

Most algorithms that QuikGraph had and this library lacked are now in: `Condensation()` of strongly connected components into a DAG, `TransitiveClosure` and `TransitiveReduction`, the Hungarian algorithm for the assignment problem (`Assignment.Hungarian`), Eulerian trails and circuits on directed graphs, `MaximalCliques`, `MaximumClique` and an approximate minimum vertex cover, offline `LowestCommonAncestors`, seeded `RandomWalk`, `IncrementalConnectedComponents`, an approximate traveling salesman tour and Kernighan–Lin bisection ([Cliques](CLIQUES.md), [Assignment](ASSIGNMENT.md), [Tours and partitions](TOURS_AND_PARTITIONS.md), [Structure analysis](STRUCTURE_ANALYSIS.md)). Each has a `graph run` command except the assignment, whose input is a matrix. [Coming from QuikGraph](COMING_FROM_QUIKGRAPH.md) lists what remains.

The graph view handles large graphs. Above 2,500 vertices plus edges it draws with WebGL on the graphics card, with the layout in a background worker: a 20,000-vertex graph moves at 60 frames per second instead of about 1, and a 100,000-vertex graph stays interactive. `graph view --live` keeps a small local server running that computes routes on demand, so routes work at any size; `GraphViewServer` offers the same from code ([Interactive graph view](VISUALIZATION.md)).

Adding edges with value-type vertices or edges no longer boxes them for the argument checks. Building a graph of 400,000 edges allocates 0.76 times as much memory as QuikGraph, where it allocated 1.47 times as much ([Performance](PERFORMANCE.md)).

[Performance](PERFORMANCE.md#against-libraries-in-other-languages) now also compares the library with rustworkx, igraph and NetworKit on two SNAP graphs with about a million vertices each.

## 0.1.0-alpha.2

The edge and graph interfaces and the concrete graphs (`IEdge<TVertex>`, the read-only and mutable directed and undirected graph interfaces, `Edge<TVertex>`, `DirectedAdjacencyGraph` and `UndirectedGraph`) move from `Net.Code.Graph.Abstractions` and `Net.Code.Graph.Structures` to the root `Net.Code.Graph` namespace, so `using Net.Code.Graph;` alone is enough to build a graph and run any algorithm. Code written against 0.1.0-alpha.1 compiles again after deleting `using Net.Code.Graph.Abstractions;` and `using Net.Code.Graph.Structures;`; assemblies compiled against it must be rebuilt ([decision record](../dev/decisions/0006-graph-types-in-the-root-namespace.md)).

The graph view lays out better on narrow windows and phones: long titles no longer run under the search box, the hint no longer overlaps the legend, and the vertex card on phones is compact. Numbers in the view use English formatting to match its labels, whatever the browser's locale.

Distance measurements follow the textbook definition on graphs that are not connected: a vertex that cannot reach every other vertex has an infinite eccentricity, so such a graph has an infinite diameter, and an isolated vertex is no longer reported as the center. Directed graphs need to be strongly connected for a finite diameter ([decision record](../dev/decisions/0007-infinite-eccentricity-when-a-vertex-is-unreachable.md)).

Undirected graphs gain `ConnectedComponents()`, which groups the vertices joined by a path; directed graphs already had `WeaklyConnectedComponents()` and `StronglyConnectedComponents()`.

The weight parameter of `Eccentricity`, `Radius`, `Diameter` and `DistanceMetrics` is now called `weight`, like that of every shortest-path method, and a bad weight is reported under that name on directed and undirected graphs alike. `PageRank` rejects a NaN damping factor, and checks its options on an empty graph too.

The `graph` tool: `graph run traversal --reverse` follows edges backwards, which answers "what depends on this?" without a second file. Numbers in options, such as `--damping 0.9`, are read with a dot on every machine; before, a machine set to a language that writes decimals with a comma rejected them. `graph render` and `graph convert` without `--output` no longer overwrite a DOT input; they write `name.out.dot` next to it.

`graph run cut-vertices`, `bridges` and `maximal-matching` now call the library instead of their own code. Before, `bridges` reported parallel edges as bridges, and a long chain could overflow the stack. An invalid option value, such as `--algorithm nonsense`, now exits with 1 like every other usage error, and an edge without a usable weight exits with 4.

The documentation site is rebuilt: a graph theory course with live graphs and a playground that runs the library in the browser, an algorithm catalog, reference pages for every algorithm family, and a page for readers coming from QuikGraph.

## 0.1.0-alpha.1

This is the first alpha of the rewritten library. It shares only its package name with `Net.Code.Graph` 0.0.1-preview.1 from January 2024, and code written against that preview will not compile against it. While the version starts with 0, the API can still change between releases; every change that affects existing code is listed on this page.

Four packages are published: `Net.Code.Graph` (graphs, algorithms and implicit search), `Net.Code.Graph.Visualization` (interactive HTML views), `Net.Code.Graph.Graphviz` (Graphviz DOT output) and `Net.Code.Graph.Tool`, the `graph` command-line tool, installed with `dotnet tool install --global Net.Code.Graph.Tool --prerelease`. All target .NET 11.

The library builds graphs from collection expressions of tuples or typed edges, with value or reference types as vertices, and offers algorithms as extension methods in the `Net.Code.Graph` namespace: traversal, shortest paths with any numeric cost (Dijkstra, A*, Bellman-Ford, Johnson, all pairs), components, topological order, spanning trees, flow, matching, coloring, ranking and resilience analysis. Graphs can be changed after they are built, including removing vertices and edges, and directed graphs list incoming edges. Implicit search runs breadth-first search, Dijkstra and A* over a neighbor function, without building a graph. Algorithms run on an id-indexed core; [Performance](PERFORMANCE.md) compares it with QuikGraph 2.5.0, with the BenchmarkDotNet reports, the method and the known gaps.

`graph view <file>` turns a GraphML, DOT or GML file into a single offline HTML page with an animated layout, routes, and views for components, cycles, influence, weak points, layers, spanning trees and coloring ([Interactive graph view](VISUALIZATION.md)). The same page is available from code through `GraphView`.

Known gaps in this release, described in [What's next](ROADMAP.md): zero-copy graph views, cancellation and parallel algorithms, graph generators, public DOT and GML readers, a GPU renderer for very large graphs in the viewer, and the MSAGL bridge package, which is held back until it ships an adapter.
