# Using Net.Code.Graph with coding agents

A coding agent can answer a graph question by calling the `graph` tool and reading its JavaScript Object Notation (JSON) output, instead of writing the algorithm. This page shows how to set that up.

An agent that meets a graph question, such as the build order of a set of projects or the cheapest route between two services, tends to write a breadth-first search or a Dijkstra on the spot. That code usually works on the example and fails on the cases that matter: a cycle, a vertex that cannot be reached, two parallel edges, a negative weight. The `graph` tool and the library behind it handle those cases and are tested against them, and the tool answers in a JSON format that is versioned and documented, so the agent reads fields instead of parsing text. This page covers when to call the tool and when to write C#, the JSON contract, how an agent checks an answer with a certificate, how the tool chooses the algorithm for a question, how a person sees a result on the graph, the Model Context Protocol (MCP) server that lets an agent call the tool without a shell, the plain-text documentation for agents, and a skill file that teaches an agent the loop.

## The tool or C#

Call the tool when the graph is data: a file in the repository, the output of another command, or a graph the agent can write as text. The tool reads GraphML, DOT, Graph Modelling Language (GML), JSON Graph Format files (`.json`) and edge lists as comma-separated values (CSV) or tab-separated values (TSV), whose header row names a `source` and a `target` column, every other column becoming an edge attribute such as `weight`. An edge list is read as a directed graph unless `--undirected` is given, and `--vertices` names a second CSV file with an `id` column and a column per vertex attribute. The format is detected from the file name or the content, and [The graph tool](GRAPH_CLI.md) lists every command with its options. A .NET solution or project becomes a graph with `graph import dotnet`, which writes an edge from each project to every project it references, as DOT or any of the formats above. [Install](INSTALL.md) explains how to install the tool.

```bash
graph run topological-sort --input dependency-dag.dot --json
```

```json
{
  "schemaVersion": 1,
  "command": "run topological-sort",
  "hasCycle": false,
  "order": ["WebApp", "Api", "Auth", "Domain", "Persistence"],
  "cycleVertices": []
}
```

Write C# with the `Net.Code.Graph` package when the graph lives in a .NET program: when it is built from the program's own objects, changes while the program runs, or feeds an answer back into the program. The same question in C# is one call, with the same answer as the tool:

```csharp
using Net.Code.Graph;

var dependencies = Graph.CreateDirected<string>(
[
    ("WebApp", "Api"), ("WebApp", "Auth"), ("Api", "Domain"), ("Auth", "Domain"), ("Domain", "Persistence"),
]);

var sort = dependencies.TopologicalSort();
Console.WriteLine(string.Join(", ", sort.Order)); // WebApp, Api, Auth, Domain, Persistence
```

The [quickstart](QUICKSTART.md) and the [algorithm catalog](ALGORITHMS.md) cover the library.

## The JSON contract

With `--json`, every command writes exactly one JSON object to standard output and nothing else. The object starts with `schemaVersion`, which is `1`, and `command`, such as `"run shortest-path"`, and the answer follows. The output is deterministic: the same input and options give byte-identical output on every run, so an agent can compare two runs or quote a result that a person can reproduce. A result that says no, such as a graph with a cycle or a target that cannot be reached, is an answer with exit code 0, not an error.

```bash
graph run shortest-path --input route-map.dot --source A --target F --json
```

```json
{
  "schemaVersion": 1,
  "command": "run shortest-path",
  "algorithm": "dijkstra",
  "source": "A",
  "target": "F",
  "reachable": true,
  "distance": 6,
  "path": ["A", "B", "D", "E", "F"],
  "hasNegativeCycle": false,
  "negativeCycleVertices": []
}
```

When a command fails, the object holds `error` instead of the answer, and the process exits with the code in it. The error has a `code` (`usage-error`, `io-error`, `graph-parse-error`, `algorithm-error`, `dependency-missing` or `runtime-error`), the `exitCode`, the `message` and a `hint` that names the next step, or `null` where the tool knows none. A parse error adds the `location` of the problem. An agent should act on the hint rather than guess: for a vertex that was not found, the hint names the command that lists every vertex id.

```json
{
  "schemaVersion": 1,
  "command": "run shortest-path",
  "error": {
    "code": "algorithm-error",
    "exitCode": 4,
    "message": "Target vertex \u0027Z\u0027 was not found.",
    "hint": "Vertex ids are case-sensitive and must match the input exactly; \u0027graph run components --input route-map.dot --json\u0027 lists every vertex id."
  }
}
```

Every command's output has a JSON Schema, published under [schemas/v1](schemas/v1/run-shortest-path.json) with one file per command and `error.json` for failures. `graph schema --list` names the schemas and `graph schema run shortest-path` prints one, so an agent can learn the fields of a command without leaving the terminal. Within version 1, fields are only added and never removed, renamed or retyped, so a consumer must ignore fields it does not know. [JSON output](GRAPH_CLI.md#json-output) and [Exit codes](GRAPH_CLI.md#exit-codes) give the full rules.

An agent does not need to write a temporary file for a graph it builds itself. `--input -` reads the graph from standard input, and `--input-format graphml`, `dot`, `gml`, `json` or `edge-list` names its format where the content does not show it:

```bash
echo "digraph { a -> b; b -> c; c -> a }" | graph run topological-sort --input - --json
```

This graph has a cycle, so the answer is `"hasCycle": true` with the vertices of the cycle in `cycleVertices`, and the exit code is 0.

## Checking an answer

An agent that reports a result should be able to show that it holds. `--verify` makes the tool check its own answer with a certificate, a small piece of evidence that a separate checker validates against the graph: the distances and parent edges that prove a shortest path optimal, or the cycle that proves no build order exists. It works on `shortest-path`, `all-pairs`, `topological-sort`, `components`, `maximal-matching`, `bipartite-matching`, `coloring`, `minimum-coloring`, `isomorphism`, `bipartite`, `max-flow`, `spanning-tree` and `assignment`. On any other `run` command it is a usage error (exit code 1) whose hint lists these commands, so an agent can add `--verify` wherever it might apply and drop it when the hint says so.

With `--json`, the output gains two fields after the answer. `certificate` holds the evidence, with edges written as edge references (the edge's ends and its position in the input file), so that another program can check it again. `verification` holds `valid`, the `claim` and the `violations` found. The claim says what a valid certificate proves: `optimal` means the answer is the best there is, or for an order or a partition that it is correct; `feasible` that it obeys the rules but may not be the best, as for the tool's greedy matching and coloring; `witnessed` that a "no" comes with its evidence, such as a cycle; and `unverifiable` that a "no" has no short proof, as for two graphs that are not isomorphic, which is reported as not valid so that it never reads as verified.

A certificate that fails does not change the exit code: the command ran, and the verdict is in `verification`. An agent must therefore read `verification.valid` and not rely on exit code 0. The A* search (`--algorithm astar`) below uses a heuristic that overestimates the cost from B, so it misses the cheaper route through B. The tool certifies the distances with a full Dijkstra run, finds that the reported path costs more than the certified distance, and says so in a `path-cost` violation, while the process still exits with 0:

```bash
echo 'digraph { A [h=0]; B [h=10]; C [h=0]; D [h=0]; A -> B [weight=1]; B -> D [weight=1]; A -> C [weight=2]; C -> D [weight=2] }' | graph run shortest-path --input - --source A --target D --algorithm astar --heuristic-key h --json --verify
```

```json
{
  "schemaVersion": 1,
  "command": "run shortest-path",
  "algorithm": "astar",
  "source": "A",
  "target": "D",
  "reachable": true,
  "distance": 4,
  "path": ["A", "C", "D"],
  "hasNegativeCycle": false,
  "negativeCycleVertices": [],
  "certificate": {
    "algorithm": "dijkstra",
    "source": "A",
    "distances": { "A": 0, "B": 1, "C": 2, "D": 2 },
    "parentEdges": {
      "B": { "source": "A", "target": "B", "index": 0 },
      "C": { "source": "A", "target": "C", "index": 2 },
      "D": { "source": "B", "target": "D", "index": 1 }
    },
    "negativeCycle": []
  },
  "verification": {
    "valid": false,
    "claim": "optimal",
    "violations": [
      {
        "kind": "path-cost",
        "message": "The reported path to \u0027D\u0027 costs 4, but the certified distance is 2.",
        "vertices": ["D"],
        "edges": []
      }
    ]
  }
}
```

The same command with the default Dijkstra algorithm returns the path A, B, D with distance 2 and `"valid": true`. [Checking results](CHECKING_RESULTS.md#on-the-command-line) shows the text output and explains every claim and the checks behind it.

An agent can also check an answer that another agent, or an earlier run, produced. `graph verify --input <graph> --payload <result.json> --json` rebuilds the answer from the result's `certificate`, checks it against the graph and returns `verifiedCommand` and a fresh `verification`, without running the algorithm and without trusting the `verification` written in the result. A reviewer agent that receives `path.json` from another one runs it on the same graph and reports the verdict; a result that was edited after it was written fails. It works on results of `run` written with `--verify --json`; [The graph tool](GRAPH_CLI.md#checking-an-answer) lists the commands.

## Asking a question

An agent that knows the question but not the algorithm should not have to pick one. `graph questions` lists the graph questions the tool answers, each with a key such as `shortest-path`, `order` or `matching` and a title, and `graph questions <key> --json` gives one question in full: the practical problems it answers, its inputs, whether it applies to directed or undirected graphs, the `graph run` commands that can answer it and the pages that explain it. The same catalogue is published as [questions.json](questions.json), and [Typical graph problems](PROBLEMS.md) shows the key of each practical problem's question.

```bash
graph questions
graph questions matching --json
```

`graph solve <key>` answers the question in one step. It measures the facts about the graph that the question's rules use, chooses the algorithm by a fixed rule, runs the equivalent `graph run` command and checks the result with a certificate where that command has a checker. The question's inputs are options with the same names as on `graph run`, such as `--source` and `--target`. Below, the graph has a triangle, so it is not bipartite, and the tool chooses the greedy matching over Hopcroft–Karp and says why:

```bash
echo 'graph { a -- b; b -- c; c -- a; c -- d }' | graph solve matching --input - --json
```

```json
{
  "schemaVersion": 1,
  "command": "solve",
  "question": "matching",
  "facts": {
    "directed": false,
    "vertexCount": 4,
    "edgeCount": 4,
    "isBipartite": false
  },
  "choice": {
    "algorithm": "greedy-maximal",
    "reasons": [
      "The graph is not bipartite: it has a cycle of odd length.",
      "The greedy matching is maximal, not necessarily maximum: no pair can be added, but a larger matching may exist."
    ],
    "runCommand": "graph run maximal-matching --input -"
  },
  "rejected": [
    {
      "algorithm": "hopcroft-karp",
      "reason": "Hopcroft\u2013Karp needs a bipartite graph, and this graph has a cycle of odd length."
    }
  ],
  "result": {
    "inputDirected": false,
    "algorithm": "greedy",
    "edges": [
      {
        "source": "a",
        "target": "b"
      },
      {
        "source": "c",
        "target": "d"
      }
    ]
  },
  "verification": {
    "valid": true,
    "claim": "feasible",
    "violations": []
  },
  "links": {
    "docs": [
      "https://co-creative.github.io/netgraph/graph-theory/weak-points-and-matchings.html",
      "https://co-creative.github.io/netgraph/MATCHING_AND_COLORING.html"
    ],
    "playground": null
  }
}
```

The `facts` are the measurements the rule used, `choice` names the `algorithm` with its `reasons` and the `runCommand` that gives the same `result`, and `rejected` holds every other candidate with the reason it lost. The `result` is what `runCommand` prints with `--json`, and `verification` is the verdict of its certificate, or `null` when the command has no checker, so an agent reads it as in the previous section: here the claim is `feasible`, because a greedy matching obeys the rules but may not be the largest. `links` holds the pages that explain the question and, when the input is one of the site's sample graphs, a playground link that opens the same question there. `--explain-only` stops after the choice, with `result` and `verification` set to `null`, and `--no-verify` skips the check. A key that is not in the catalogue is a usage error whose hint names `graph questions`. [questions and solve](GRAPH_CLI.md#questions-and-solve) lists the rule of each question.

## Showing a result on the graph

A person checks an answer fastest on the graph itself, and `graph view` draws a result over the graph it was computed on: the path that was found, the cycle that blocks a build order, the cut behind a flow value or the sides of a bipartite graph. The marked vertices and edges are drawn over the dimmed graph, and when the result was checked, the legend shows the verdict: a badge such as "verified: optimal", or the violations listed and their vertices and edges drawn in red. The page is a single HTML file that works offline.

`--view` on `graph solve` or on a `run` command runs the command and writes the page in one step. An agent should not open a browser that nobody asked for, so it adds `--no-open`, names the page with `--output` and gives the person the path. With `--json`, standard output keeps only the command's JSON, so the agent reads the answer as before, and the line that names the page, such as `Wrote 'C:\work\order.html'.`, goes to standard error:

```bash
graph solve order --input walks-and-cycles.dot --json --view --no-open --output order.html
```

On the walks-and-cycles sample there is no build order. The JSON on standard output is the usual `solve` answer, with `"hasCycle": true`, `cycleVertices` A to E and a verification with the claim `witnessed`, and `order.html` opens on the cycle with the badge "verified: witnessed". The page opens on the result's view, named after the `run` command, and the address `order.html#view=overlay:topological-sort` names it; `#view=structure` shows the plain graph.

A result that was saved earlier works too. `graph view --overlay` reads a JSON result of `graph run` or `graph solve`, or `-` for standard input, and can be given several times, for example to compare two paths. `--highlight` marks vertices and edges by hand, written as `A`, `A->B` or `A--B`, without running anything first:

```bash
graph run shortest-path --input route-map.dot --source A --target F --verify --json > path.json
graph view route-map.dot --overlay path.json --no-open --output path.html
graph view route-map.dot --highlight "A->B,B->D" --no-open --output marked.html
```

Results that name parts of the graph have a view: `shortest-path`, `k-shortest-paths`, `traversal`, `topological-sort`, `components`, `cut-vertices`, `bridges`, `maximal-matching`, `coloring`, `minimum-coloring`, `communities`, `bipartite`, `cliques`, `vertex-cover`, `tour`, `optimal-tour`, `bisection`, `eulerian`, `hamiltonian-cycle`, `condensation`, `transitive-reduction`, `lowest-common-ancestor`, `random-tree`, `random-walk`, `max-flow`, `spanning-tree` and `bipartite-matching`, and `graph solve` when it runs one of them. Results that are numbers or tables, such as `pagerank` or `all-pairs`, have none: `--view` is a usage error (exit code 1) whose message lists the commands above, and the agent drops `--view` and reports the numbers. A result that names a vertex or edge the input doesn't have is a usage error too, since it was most likely written for another file. `--output`, `--no-open` and `--live` without `--view` are usage errors as well. [Checking a result visually](VISUALIZATION.md#checking-a-result-visually) describes the page.

## The MCP server

An agent host that speaks the Model Context Protocol (MCP), such as Claude Code, Visual Studio Code with GitHub Copilot, or Codex, can call the tool directly instead of through a shell. `graph mcp` runs the server: the host starts it, lists its tools with their inputs, and calls them with JSON. Each tool matches a command and returns the JSON object that command prints with `--json`, so everything on this page applies unchanged: `questions`, `inspect`, `solve`, `run`, `verify`, `convert`, `generate` and `schema`, and `view` when writing is allowed. A tool takes the graph as `graph` text, which spares the agent a temporary file, or as the `path` of a file in the workspace, and an error comes back as the same `error` object with its code and hint. The server also offers the command reference, the question catalogue, the JSON schemas and [Checking results](CHECKING_RESULTS.md) as resources, and a prompt, `analyze-graph`, that sets the loop of this page.

For Claude Code, register the installed tool with `claude mcp add graph -- graph mcp`, or commit a `.mcp.json` file at the root of the repository so that everyone who works on it gets the server:

```json
{
  "mcpServers": {
    "graph": {
      "type": "stdio",
      "command": "graph",
      "args": ["mcp", "--root", "."]
    }
  }
}
```

For Visual Studio Code, the same server goes into `.vscode/mcp.json`:

```json
{
  "servers": {
    "graph": {
      "type": "stdio",
      "command": "graph",
      "args": ["mcp", "--root", "${workspaceFolder}"]
    }
  }
}
```

The server reads only below `--root`, by default the directory it starts in, and refuses a path that leads outside it, through `..` or through a link. It writes nothing unless `--allow-write` is given; then the `view` tool writes HTML pages under the root and replaces an existing file only when the call sets `force`. It never opens a browser: the agent gives the person the page's path. `--max-vertices` (100,000 by default) refuses larger graphs before any algorithm runs, and `--timeout` (30 seconds) ends a call that takes longer with a `runtime-error`. [The graph tool](GRAPH_CLI.md#mcp) lists the options.

## Documentation as plain text

The documentation site publishes every page as Markdown next to its HTML page, so `https://co-creative.github.io/netgraph/GRAPH_CLI.md` is the clean text of [The graph tool](GRAPH_CLI.md). Two files follow the `llms.txt` convention for large language model (LLM) tools: [llms.txt](https://co-creative.github.io/netgraph/llms.txt) lists every page with a one-line summary and every sample graph, and [llms-full.txt](https://co-creative.github.io/netgraph/llms-full.txt) holds all pages in one file. Point an agent at `llms.txt` and it can fetch the pages it needs. The sample graphs it lists, such as [route-map.dot](graph-theory/dot/route-map.dot), are ready-made inputs for trying a command.

## The skill file

A skill is a Markdown file that an agent loads when a task matches its description. The [Net.Code.Graph skill](https://co-creative.github.io/netgraph/agent-skill/SKILL.md) teaches the loop: get the graph into a file the tool reads, choose a question from `graph questions`, answer it with `graph solve` and `--json`, check the exit code and act on the hint, check `verification`, report the answer with the fields and the reasons it rests on, and write a page with `--view --no-open --output` that shows the result on the graph, for the person to open. Save it as `.claude/skills/net-code-graph/SKILL.md` for Claude Code, or as `.github/skills/net-code-graph/SKILL.md` for GitHub Copilot, in the repository where the agent works.

Without the skill, a short instruction in the agent's prompt or in the repository's `AGENTS.md` sets the same loop:

```text
For questions about graphs (dependencies, routes, cycles, components, rankings), use the `graph` tool
(dotnet tool install --global Net.Code.Graph.Tool) instead of writing the algorithm. Find the question's key
with `graph questions` and answer it with `graph solve <key> --input <file> --json`, which chooses the algorithm
and checks its result. Check the exit code and follow error.hint on failure, check that verification.valid is
true, quote the fields and the reasons the answer rests on, and add
`--view --no-open --output <page>.html` so I can check the result on the graph; give me the page's path. The commands are described in
https://co-creative.github.io/netgraph/GRAPH_CLI.md.
```

An agent host that speaks MCP can use [the server](#the-mcp-server) instead of the shell; the skill's loop is the same with the tools in place of the commands.
