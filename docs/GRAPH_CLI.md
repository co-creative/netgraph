# Graph CLI

`graph` is the first-party .NET tool for `Net.Code.Graph` graph workflows.
It is implemented with the Cocona CLI framework.

## Capabilities

The tool can inspect GraphML, DOT, and GML files, render them to DOT/SVG/PNG, and convert supported inputs to DOT. It also runs algorithm scenarios directly from input graphs, including shortest paths, traversal (`bfs`/`dfs`), topological sort, component analysis, and undirected-projection analyses for cut vertices, bridges, and greedy maximal matching.

## Build and run from source

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- --help
```

## Install as a local dotnet tool

```bash
dotnet pack src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -c Release
dotnet new tool-manifest
dotnet tool install --local --add-source src/Net.Code.Graph.Tool/bin/Release Net.Code.Graph.Tool
dotnet tool run graph -- --help
```

## Commands

### Inspect

```bash
graph inspect --input sample.graphml
graph inspect --input sample.dot --json
graph inspect --input sample.gml --json
```

### Render

```bash
graph render --input sample.graphml --format dot --output sample.dot
graph render --input sample.dot --format svg --output sample.svg
graph render --input sample.gml --format png --output sample.png
```

For `svg/png`, Graphviz must be installed and `dot` must be available on `PATH`.

### Convert

```bash
graph convert --input sample.graphml --to dot --output sample.dot
graph convert --input sample.dot --to dot --output normalized.dot
graph convert --input sample.gml --to dot --output sample.dot
```

### Run algorithm scenario: shortest-path

```bash
graph run shortest-path --input weighted.graphml --source A --target C
graph run shortest-path --input weighted.dot --source A --target C --algorithm bellman-ford --json
graph run shortest-path --input weighted.gml --source A --target C --algorithm astar --heuristic-key h --json
```

Defaults:

By default, shortest-path uses `--algorithm dijkstra` and `--weight-key weight`.

### Run algorithm scenario: traversal

```bash
graph run traversal --input dependency.dot --start WebApp --strategy bfs --json
graph run traversal --input dependency.dot --start WebApp --strategy dfs
```

Defaults:

By default, traversal uses `--strategy bfs`.

### Run algorithm scenario: topological-sort

```bash
graph run topological-sort --input dependency.dot --json
```

### Run algorithm scenario: components

```bash
graph run components --input graph.dot --kind weak --json
graph run components --input graph.dot --kind strong
```

Defaults:

By default, components uses `--kind weak`.

### Run algorithm scenario: cut-vertices / bridges / maximal-matching

```bash
graph run cut-vertices --input undirected.dot --json
graph run bridges --input undirected.dot --json
graph run maximal-matching --input bipartite.dot --json
```

Notes:

These commands operate on the undirected projection of the input graph. `maximal-matching` uses a greedy strategy, so the result is maximal but not guaranteed to be maximum.

## Exit codes

Exit codes are `0` for success, `1` for usage/validation errors, `2` for I/O errors, `3` for GraphML parse/support errors, `4` for algorithm execution errors, `5` for missing dependencies (for example Graphviz `dot`), and `6` for runtime failure from external tool execution.
