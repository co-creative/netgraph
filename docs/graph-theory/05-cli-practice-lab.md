# CLI Practice Lab

This command-line interface (CLI) lab uses the DOT files in this folder to reinforce graph theory with fast feedback.

The intent is to shorten the loop between theory and observation. Instead of reading definitions in isolation, you can run a command, inspect concrete output, edit the graph, and rerun immediately. That loop builds intuition quickly and helps verify assumptions before writing production algorithm code.

## Step 1: Inspect Graph Shape

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
```

Goal:

Confirm that `isDirected` differs between undirected and directed graphs, and verify that vertex/edge counts match what you expect from each DOT file.

Treat this as a model-validation step. If counts or directedness are wrong here, every downstream algorithm result will be misleading.

## Step 2: Render to SVG for Visual Review

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- render --input docs/graph-theory/dot/dependency-dag.dot --format svg --output docs/graph-theory/dot/dependency-dag.svg
```

Requirement: Graphviz `dot` must be available on `PATH`.

Rendering is especially useful when a graph is small enough to reason about visually. It helps catch accidental disconnected regions, unexpected cycles, or mislabeled edges before deeper analysis.

## Step 3: Run Shortest Path Scenarios

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm astar --heuristic-key h --json
```

Goal:

Compare returned `path` and `distance`, and confirm that A* consumes `h` node attributes successfully.

When both algorithms return the same optimal path, that is expected for admissible heuristics. Differences in explored states or performance are still meaningful, especially on larger graphs, because they reflect search efficiency rather than correctness.

## Step 4: Modify and Re-Run

1. Edit `docs/graph-theory/dot/route-map.dot` and add a cheaper route.
2. Re-run shortest-path commands.
3. Explain why the chosen path changed.

This is the core learning mechanism: alter one structural property, then verify how algorithm behavior responds. Small controlled edits make causality obvious.

## Suggested Reflection Questions

1. Which concepts are easiest to see in DOT first, then code?
2. How does vertex/edge modeling affect your algorithm ergonomics?
3. Which algorithm would you standardize on for your current domain?

## Extended Challenges

1. Run `inspect` on `docs/graph-theory/dot/types-complete-k4.dot` and infer its density.
2. Render `docs/graph-theory/dot/walks-and-cycles.dot` to SVG and mark one cycle.
3. Inspect `docs/graph-theory/dot/cut-vertex-bridge.dot` and manually identify one bridge before coding.

Previous: [Shortest Paths](04-shortest-paths.md)  
Next: [Types of Graphs](06-types-of-graphs.md)
