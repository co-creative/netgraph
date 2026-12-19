# Using Net.Code.Graph with coding agents

A coding agent can answer a graph question by calling the `graph` tool and reading its JavaScript Object Notation (JSON) output, instead of writing the algorithm. This page shows how to set that up.

An agent that meets a graph question, such as the build order of a set of projects or the cheapest route between two services, tends to write a breadth-first search or a Dijkstra on the spot. That code usually works on the example and fails on the cases that matter: a cycle, a vertex that cannot be reached, two parallel edges, a negative weight. The `graph` tool and the library behind it handle those cases and are tested against them, and the tool answers in a JSON format that is versioned and documented, so the agent reads fields instead of parsing text. This page covers when to call the tool and when to write C#, the JSON contract, the plain-text documentation for agents, and a skill file that teaches an agent the loop.

## The tool or C#

Call the tool when the graph is data: a file in the repository, the output of another command, or a graph the agent can write as text. The tool reads GraphML, DOT, Graph Modelling Language (GML), JSON Graph Format files (`.json`) and edge lists as comma-separated values (CSV) or tab-separated values (TSV), whose header row names a `source` and a `target` column, every other column becoming an edge attribute such as `weight`. An edge list is read as a directed graph. The format is detected from the file name or the content, and [The graph tool](GRAPH_CLI.md) lists every command with its options. [Install](INSTALL.md) explains how to install the tool.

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

An agent does not need to write a temporary file for a graph it builds itself. `--input -` reads the graph from standard input, and `--input-format graphml`, `dot` or `gml` names its format where the content does not show it:

```bash
echo "digraph { a -> b; b -> c; c -> a }" | graph run topological-sort --input - --json
```

This graph has a cycle, so the answer is `"hasCycle": true` with the vertices of the cycle in `cycleVertices`, and the exit code is 0.

## Documentation as plain text

The documentation site publishes every page as Markdown next to its HTML page, so `https://jhgbrt.github.io/graph/GRAPH_CLI.md` is the clean text of [The graph tool](GRAPH_CLI.md). Two files follow the `llms.txt` convention for large language model (LLM) tools: [llms.txt](https://jhgbrt.github.io/graph/llms.txt) lists every page with a one-line summary and every sample graph, and [llms-full.txt](https://jhgbrt.github.io/graph/llms-full.txt) holds all pages in one file. Point an agent at `llms.txt` and it can fetch the pages it needs. The sample graphs it lists, such as [route-map.dot](graph-theory/dot/route-map.dot), are ready-made inputs for trying a command.

## The skill file

A skill is a Markdown file that an agent loads when a task matches its description. The [Net.Code.Graph skill](https://jhgbrt.github.io/graph/agent-skill/SKILL.md) teaches the loop: get the graph into a file the tool reads, choose the command, run it with `--json`, check the exit code and act on the hint, report the answer with the fields it rests on, and offer `graph view` so that a person can see the result. Save it as `.claude/skills/net-code-graph/SKILL.md` for Claude Code, or as `.github/skills/net-code-graph/SKILL.md` for GitHub Copilot, in the repository where the agent works.

Without the skill, a short instruction in the agent's prompt or in the repository's `AGENTS.md` sets the same loop:

```text
For questions about graphs (dependencies, routes, cycles, components, rankings), use the `graph` tool
(dotnet tool install --global Net.Code.Graph.Tool) instead of writing the algorithm. Run commands with --json,
check the exit code and follow error.hint on failure, quote the fields the answer rests on, and suggest
`graph view <file>` so I can check the result. The commands are described in
https://jhgbrt.github.io/graph/GRAPH_CLI.md.
```

[What's next](ROADMAP.md#working-with-coding-agents) describes the planned additions for coding agents.
