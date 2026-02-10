# Graph CLI

`graph` is the first-party .NET tool for `Net.Code.Graph` graph workflows.
It is implemented with the Cocona CLI framework.

## Capabilities

1. Inspect a GraphML, DOT, or GML file.
2. Render GraphML/DOT/GML to DOT/SVG/PNG.
3. Convert GraphML/DOT/GML to DOT.
4. Run shortest-path scenarios directly on input graphs.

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
1. `--algorithm dijkstra`
2. `--weight-key weight`

## Exit codes

1. `0` success
2. `1` usage/validation error
3. `2` I/O error
4. `3` GraphML parse/support error
5. `4` algorithm execution error
6. `5` dependency missing (for example Graphviz `dot`)
7. `6` runtime failure from external tool execution
