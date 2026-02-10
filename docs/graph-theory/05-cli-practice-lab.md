# CLI Practice Lab

This lab uses the DOT files in this folder to reinforce graph theory with fast feedback.

## Step 1: Inspect Graph Shape

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
```

Goal:

1. Confirm `isDirected` differs between undirected and directed graphs.
2. Confirm vertex and edge counts match what you see in each DOT file.

## Step 2: Render to SVG for Visual Review

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- render --input docs/graph-theory/dot/dependency-dag.dot --format svg --output docs/graph-theory/dot/dependency-dag.svg
```

Requirement: Graphviz `dot` must be available on `PATH`.

## Step 3: Run Shortest Path Scenarios

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm astar --heuristic-key h --json
```

Goal:

1. Compare returned `path` and `distance`.
2. Confirm A* consumes `h` node attributes successfully.

## Step 4: Modify and Re-Run

1. Edit `docs/graph-theory/dot/route-map.dot` and add a cheaper route.
2. Re-run shortest-path commands.
3. Explain why the chosen path changed.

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
