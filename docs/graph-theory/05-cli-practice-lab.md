# CLI Practice Lab

Before a release, is the routing and dependency data in source files valid enough for a go/no-go decision?

## Concept

The fastest learning loop in graph work is inspect, change, and re-run. A command-line interface (CLI) makes that loop cheap because you can check directedness, counts, connectivity, and algorithm outputs directly on source files. This helps separate modeling mistakes from algorithm mistakes early, which is one of the most valuable habits in graph engineering.

## Model It with `Net.Code.Graph`

The CLI and library share the same conceptual model, so you can move between them without translation friction.

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string>(
[
    new("A", "B"),
    new("B", "C"),
    new("A", "C")
]);
```

The same vertices and edges can be expressed in DOT, GML, or GraphML and inspected via CLI.

## Solve the Question

Start with shape validation:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/social-network.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/dependency-dag.dot --json
```

Then render when visual checks are useful:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- render --input docs/graph-theory/dot/dependency-dag.dot --format svg --output docs/graph-theory/dot/dependency-dag.svg
```

Run algorithm scenarios:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source A --target F --algorithm astar --heuristic-key h --json
```

Add structure and risk diagnostics:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run components --input docs/graph-theory/dot/walks-and-cycles.dot --kind strong --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run cut-vertices --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run resilience --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
```

Finally, modify one graph property and re-run to observe causal change:

1. Edit `docs/graph-theory/dot/route-map.dot` and add a cheaper route.
2. Re-run shortest-path commands.
3. Explain why the chosen path changed.

## Suggested Reflection Questions

1. Which concepts are easiest to validate in CLI before writing code?
2. Which mismatches between expected and actual outputs indicate modeling problems?
3. Which algorithm command would you automate in your normal workflow?

Previous: [Shortest Paths](04-shortest-paths.md)  
Next: [Types of Graphs](06-types-of-graphs.md)

