# What's next

This page lists planned work. It has no dates, and the order can change; the [release notes](RELEASE_NOTES.md) list what has shipped. If something you need is missing, open an issue on [GitHub](https://github.com/jhgbrt/graph/issues).

## Working with coding agents

The library and the `graph` tool will be made easier to use for coding agents, with results a person can check quickly. Every `--json` output will carry a version and a published JSON Schema. Errors will come back as JSON with a suggested next step, and graphs can be piped in on standard input. Results will come with certificates: a `Verify` method checks the answer against the graph and says whether it is proved optimal, only feasible, or a witnessed "no", such as the cycle that blocks a build order or the odd cycle that shows a graph is not bipartite. The tool will gain commands for maximum flow and minimum cut, minimum spanning trees, maximum bipartite matching, all-pairs shortest paths, and the assignment problem read from a CSV cost matrix.

A catalogue of graph questions will be published as data. A `graph solve` command will pick the algorithm from facts about the graph, such as negative weights or cycles, and state why it chose that algorithm. The graph viewer will show a result, its certificate or a failed check on top of the graph. A Model Context Protocol (MCP) server, `graph mcp`, will give agents direct access to all of this. The site will publish an `llms.txt` index and the pages as plain Markdown, along with a guide and a skill file for coding agents.

## Getting graphs in

The library and the tool will read and write the JSON Graph Format and CSV edge lists, so data exported from a database, a spreadsheet or an API can be analysed without converting it to DOT first. A `graph import dotnet` command will turn a .NET solution or project into its project and package reference graph, ready for a build order or a dependency cycle check.

## Algorithms

Exact answers to hard problems, such as a Hamiltonian cycle or the smallest number of colors, need a contract that general algorithms do not: a time limit and a best answer so far. They will be added only with that contract. For other hard problems the library already offers fast heuristics, such as traveling salesman tours, Kernighan–Lin bisection and an approximate vertex cover, and a maximum clique search that can be cancelled.

## Speed and memory

Every algorithm family runs on the id-indexed core described in [Performance](PERFORMANCE.md). On million-vertex graphs, single-source Dijkstra is 13 to 17 % slower than NetworKit's; that gap is the next target. Breadth-first search will switch to bottom-up steps when the frontier is large (direction-optimizing search), and PageRank will use single-instruction, multiple-data (SIMD) arithmetic, the two techniques behind most GraphBLAS gains. Graphs from the GAP Benchmark Suite, with tens of millions of vertices, will be added to the comparison with other libraries.

## From QuikGraph

A few QuikGraph features still have no counterpart; [Coming from QuikGraph](COMING_FROM_QUIKGRAPH.md#not-available-yet) lists them. They will be added when there is demand for them.
