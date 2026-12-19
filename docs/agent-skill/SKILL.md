---
name: net-code-graph
description: Answer graph questions (shortest paths, build orders, cycles, components, cut vertices, rankings, communities) on graph files with the graph tool of Net.Code.Graph instead of writing the algorithm yourself.
---

# Net.Code.Graph graph tool

Use this skill when a task asks a question about a graph: a dependency graph, a route map, a call graph, a network of services or people. Typical questions are the cheapest route between two vertices, an order in which to build a set of projects, whether a dependency cycle exists, which components hang together, which vertex or edge is a single point of failure, and which vertices matter most. The `graph` command-line tool of Net.Code.Graph answers them with tested algorithms. Call it instead of writing your own Dijkstra or topological sort, which is where edge cases such as cycles, unreachable vertices and parallel edges go wrong.

The tool is a .NET global tool. If `graph --version` fails, install it with `dotnet tool install --global Net.Code.Graph.Tool`. The full guide is at https://jhgbrt.github.io/graph/AI_AGENTS.md and the command reference at https://jhgbrt.github.io/graph/GRAPH_CLI.md.

## The loop

1. **Get the graph into a file the tool reads.** The tool reads GraphML, DOT, Graph Modelling Language (GML), JSON Graph Format (`.json`) and comma- or tab-separated edge lists (`.csv`, `.tsv`) whose header row names a `source` and a `target` column. It detects the format from the file name or the content. An edge list is read as a directed graph, and every other column becomes an edge attribute, such as `weight`. A graph you build in memory needs no file: pipe it in with `--input -`, and add `--input-format graphml`, `dot` or `gml` if the tool cannot detect the format.
2. **Choose the command.** `graph run` lists the algorithms, and the reference above says what each one answers. `graph inspect --input <file> --json` tells you whether the graph is directed and how many vertices and edges it has.
3. **Run it with `--json`.** The tool then writes exactly one JSON (JavaScript Object Notation) object to standard output. It starts with `schemaVersion` (1) and `command`, and the answer follows. The same input and options always give the same bytes.
4. **Check the exit code before reading the answer.** 0 is success. On failure the object holds `error` instead of the answer, with a `code`, the `exitCode`, a `message` and a `hint` that names the next step (or `null`); a parse error adds a `location` with the `line`. Follow the hint, for example to list the vertex ids when a vertex was not found, instead of guessing.
5. **Report the answer with what it rests on.** Name the input file, the command and the fields you used, such as `path` and `distance`, or `hasCycle` and `cycleVertices`. An answer such as "no path" or "has a cycle" is a result, not an error.
6. **Offer a view.** Suggest `graph view <file>` so that the person can see the graph and click the route or the components themselves. It opens a browser, so offer it rather than running it unasked.

## Commands

```bash
graph inspect --input deps.dot --json
graph run topological-sort --input deps.dot --json
graph run shortest-path --input routes.dot --source A --target F --json
graph run components --input deps.dot --kind strong --json
graph run cut-vertices --input network.dot --json
graph run bridges --input network.dot --json
graph run pagerank --input links.dot --json
graph run communities --input people.dot --seed 7 --json
graph convert --input routes.graphml --to dot
graph view routes.dot
```

Every `--json` output has a JSON Schema. `graph schema --list` names them, and `graph schema run shortest-path` prints one. They are also published on the site, one file per command, such as https://jhgbrt.github.io/graph/schemas/v1/run-shortest-path.json, and `error.json` next to it for failures. Within version 1, fields are only added, so ignore fields you don't know.

Exit codes: 1 is a usage error (unknown command, missing or invalid option, missing input file), 2 a file that cannot be read or written, 3 an input that cannot be parsed, 4 an algorithm that cannot run on this input (a missing vertex, a missing weight, the wrong kind of graph), 5 a missing program such as Graphviz, 6 a failed external program, and 129 help or an unknown option.

## When to write C# instead

Use the library, the `Net.Code.Graph` NuGet package, when the graph lives in a .NET program, changes while the program runs, or has vertices that are your own types. Every algorithm is an extension method that `using Net.Code.Graph;` brings into scope. The documentation index at https://jhgbrt.github.io/graph/llms.txt links every page as plain Markdown.
