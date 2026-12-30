---
name: net-code-graph
description: "Answer graph questions (shortest paths, build orders, cycles, components, cut vertices, rankings, communities) on graph files with the graph tool of Net.Code.Graph instead of writing the algorithm yourself: let the tool choose the algorithm for the question, and check the answers with certificates."
---

<!-- Generated from docs/agent-skill/SKILL.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# Net.Code.Graph graph tool

Use this skill when a task asks a question about a graph: a dependency graph, a route map, a call graph, a network of services or people. Typical questions are the cheapest route between two vertices, an order in which to build a set of projects, whether a dependency cycle exists, which components hang together, which vertex or edge is a single point of failure, and which vertices matter most. The `graph` command-line tool of Net.Code.Graph answers them with tested algorithms. Call it instead of writing your own Dijkstra or topological sort, which is where edge cases such as cycles, unreachable vertices and parallel edges go wrong.

The tool is a .NET tool. If `graph --version` fails, run it from its package, without installing it: `dotnet dnx Net.Code.Graph.Tool@1.2.1 --yes -- questions`, where what follows `--` is what follows `graph` in every command below. This needs the .NET 11 SDK or later. When your host has the tool's Model Context Protocol (MCP) server, `graph mcp`, registered, call its tools instead of the shell: `questions`, `inspect`, `solve`, `run`, `verify`, `convert`, `generate`, `schema` and, when writing is allowed, `view`. Each takes the graph as `graph` text or a `path` under the server's root and returns the same JSON object as the command with `--json`, so the loop below is the same. The full guide is [Using the graph command from an agent](references/AI_AGENTS.md), and the command reference is [The graph command](references/CLI.md).

## The loop

1. **Get the graph into a file the tool reads.** The tool reads GraphML, DOT, Graph Modelling Language (GML), JSON Graph Format (`.json`) and comma- or tab-separated edge lists (`.csv`, `.tsv`) whose header row names a `source` and a `target` column. It detects the format from the file name or the content. An edge list is read as a directed graph unless you add `--undirected`, every other column becomes an edge attribute, such as `weight`, and `--vertices <file>` adds a vertex table with an `id` column. For the projects of a .NET solution, `graph import dotnet <solution> --output deps.dot` writes the project reference graph. A graph you build in memory needs no file: pipe it in with `--input -`, and add `--input-format graphml`, `dot`, `gml`, `json` or `edge-list` if the tool cannot detect the format.
2. **Choose the question.** `graph questions` lists the questions the tool answers, each with a key and a title, such as `shortest-path`, `order` (a build order), `cycles`, `components`, `critical-points`, `matching`, `spanning-tree`, `max-flow`, `all-pairs` and `rank`. `graph questions <key> --json` gives one question in full: the problems it answers, its `inputs` (with `required` and `default`), `appliesTo` (directed, undirected or both) and the `candidates`, the `graph run` commands that can answer it. The catalogue is also published at https://co-creative.github.io/netgraph/questions.json. `graph inspect --input <file> --json` tells you whether the graph is directed and how many vertices and edges it has.
3. **Solve it with `--json`.** `graph solve <key> --input <file> --json` takes the question's inputs as options with the same names as on `graph run`, such as `--source` and `--target`. It measures the facts about the graph that the question's rules use, chooses the algorithm, runs it and checks the result with a certificate where the command has a checker. It writes exactly one JSON (JavaScript Object Notation) object to standard output, starting with `schemaVersion` (1) and `command`, then the `question`, the measured `facts`, the `choice` (the `algorithm`, its `reasons` and the `runCommand`, the equivalent `graph run` command line), the `rejected` candidates with their reasons, the `result`, the `verification` and `links` to the pages that explain the question. The same input and options always give the same bytes. `--explain-only` stops after the choice, which is useful when you only want the algorithm. When no question fits, or you need a specific algorithm, call `graph run <command> --json` yourself and add `--verify` where the command supports it: `run shortest-path`, `all-pairs`, `topological-sort`, `components`, `maximal-matching`, `bipartite-matching`, `coloring`, `isomorphism`, `bipartite`, `max-flow`, `spanning-tree` and `assignment`. On other `run` commands `--verify` is a usage error whose hint lists these; drop `--verify` and run again.
4. **Check the exit code before reading the answer.** 0 is success. On failure the object holds `error` instead of the answer, with a `code`, the `exitCode`, a `message` and a `hint` that names the next step (or `null`); a parse error adds a `location` with the `line`. Follow the hint, for example to list the question keys when a key is unknown or the vertex ids when a vertex was not found, instead of guessing. When the chosen run fails, `solve` reports its error with the same exit code.
5. **Check `verification`.** A certificate that fails does not change the exit code, so exit code 0 alone does not mean the answer holds. `verification` is `null` when the command has no checker; then say that the answer is unchecked. When `valid` is false, read `violations` (each has a `kind`, a `message` and the `vertices` and `edges` involved) and report the problem instead of the answer; a `path-cost` violation on `--algorithm astar` means the heuristic overestimates, and the default Dijkstra gives the right path. `claim` says what a valid certificate proves: `optimal` (the best answer, or a correct order or partition), `feasible` (obeys the rules but may not be the best, as for greedy matching and coloring), or `witnessed` (a "no" with its evidence, such as a cycle). `unverifiable` comes with `valid` false: a "not isomorphic" answer has no short proof, so say that it is unproved.
6. **Report the answer with what it rests on.** Name the input file, the question, the chosen algorithm with its first reason, the fields of `result` you used, such as `path` and `distance`, or `hasCycle` and `cycleVertices`, and the verification claim. Quote `runCommand` so that a person can run the same algorithm again. In an `order`, each vertex comes before the vertices its edges point to; when edges point from a dependent to what it depends on, as in `graph import dotnet`, the build order is that order read backwards. An answer such as "no path" or "has a cycle" is a result, not an error. To check a result that another agent or an earlier run wrote with `--verify --json`, run `graph verify --input <file> --payload <result.json> --json`: it rebuilds the answer from the `certificate`, ignores the result's own `verification` and returns a fresh one.
7. **Offer a view.** Add `--view --no-open --output <page>.html` to the `solve` or `run` command, so that the tool also writes a page that shows the result over the graph, with the verdict as a badge such as "verified: optimal" or the violations drawn in red, and give the person the page's path. Don't open a browser unasked: without `--no-open`, `--view` opens one. With `--json`, standard output still holds only the JSON, and the line naming the page goes to standard error. A result saved earlier works too: `graph view <file> --overlay result.json --no-open --output <page>.html`, where `--overlay -` reads standard input and the option can be repeated, and `--highlight "A->B,B->D"` marks vertices and edges by hand. The page opens on the result; its address with `#view=overlay:<command>`, such as `#view=overlay:shortest-path`, opens that view. Results that are numbers or tables, such as `pagerank` and `all-pairs`, have no view: `--view` on them is a usage error whose message lists the commands that have one, so drop `--view` and run again.

## Commands

```bash
graph questions
graph questions shortest-path --json
graph inspect --input deps.dot --json
graph import dotnet MySolution.slnx --output deps.dot
graph solve order --input deps.dot --json
graph solve shortest-path --input routes.dot --source A --target F --json
graph solve matching --input people.dot --json
graph solve spanning-tree --input network.dot --explain-only --json
graph run topological-sort --input deps.dot --json --verify
graph run shortest-path --input routes.dot --source A --target F --algorithm bellman-ford --json --verify
graph run components --input deps.dot --kind strong --json --verify
graph run bipartite --input people.dot --json --verify
graph run bipartite-matching --input people.dot --json --verify
graph run coloring --input network.dot --json --verify
graph run max-flow --input pipes.dot --source s --target t --capacity-key capacity --json --verify
graph run spanning-tree --input network.dot --algorithm prim --json --verify
graph run all-pairs --input routes.dot --algorithm johnson --json --verify
graph run assignment --matrix costs.csv --json --verify
graph verify --input routes.dot --payload path.json --json
graph run cut-vertices --input network.dot --json
graph run bridges --input network.dot --json
graph run pagerank --input links.dot --json
graph run communities --input people.dot --seed 7 --json
graph convert --input routes.graphml --to dot
graph solve order --input deps.dot --json --view --no-open --output order.html
graph run shortest-path --input routes.dot --source A --target F --verify --json > path.json
graph view routes.dot --overlay path.json --no-open --output path.html
graph view routes.dot --highlight "A->B,B->F" --no-open --output marked.html
```

Every `--json` output, including `solve` and `questions`, has a JSON Schema. `graph schema --list` names them, and `graph schema run shortest-path` prints one. They are also published on the site, one file per command, such as https://co-creative.github.io/netgraph/schemas/v1/run-shortest-path.json, and `error.json` next to it for failures. Within version 1, fields are only added, so ignore fields you don't know.

Exit codes: 1 is a usage error (unknown command, missing or invalid option, missing input file), 2 a file that cannot be read or written, 3 an input that cannot be parsed, 4 an algorithm that cannot run on this input (a missing vertex, a missing weight, the wrong kind of graph), 5 a missing program such as Graphviz, 6 a failed external program, and 129 help or an unknown option.

## When to write C# instead

Use the library, the `Net.Code.Graph` NuGet package, when the graph lives in a .NET program, changes while the program runs, or has vertices that are your own types. Every algorithm is an extension method that `using Net.Code.Graph;` brings into scope. The documentation index at https://co-creative.github.io/netgraph/llms.txt links every page as plain Markdown.
