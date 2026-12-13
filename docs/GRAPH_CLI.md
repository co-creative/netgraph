# Graph CLI

`graph` is a command-line tool that reads graph files and inspects, converts, draws and analyses them, and opens them as an interactive page. It reads GraphML, DOT and GML. [Install](INSTALL.md) explains how to install it.

## Input and Output Support

Input formats: GraphML, DOT, GML.  
Render outputs: DOT, SVG, PNG.  
Convert outputs: DOT.

Algorithm scenarios are available through `graph run` for shortest path, traversal, topological sort, components, cut vertices, bridges, maximal matching, coloring, resilience, PageRank, and centrality.

## Top-Level Commands

- `graph view`
- `graph inspect`
- `graph render`
- `graph convert`
- `graph run ...`

## `view`

```bash
graph view route-map.dot
graph view network.graphml --weight-key cost --title "Network"
graph view big.gml --output report.html --no-open
graph view --input route-map.dot
```

Writes a self-contained interactive page (layout, routes, components, cycles, influence, weak points, layers, spanning tree, coloring) and opens it in the default browser. The input file can be given as a positional argument, the short form, or with `--input`, as for the other commands. Giving both, or neither, is an error. See [Visualization](VISUALIZATION.md).

## `inspect`

```bash
graph inspect --input sample.graphml
graph inspect --input sample.dot --json
graph inspect --input sample.gml --json
```

## `render`

```bash
graph render --input sample.graphml --format dot --output sample.dot
graph render --input sample.dot --format svg --output sample.svg
graph render --input sample.gml --format png --output sample.png
```

For `svg/png`, Graphviz must be installed and `dot` must be available on `PATH`.

## `convert`

```bash
graph convert --input sample.graphml --to dot --output sample.dot
graph convert --input sample.dot --to dot --output normalized.dot
graph convert --input sample.gml --to dot --output sample.dot
```

## `run shortest-path`

```bash
graph run shortest-path --input weighted.graphml --source A --target C
graph run shortest-path --input weighted.dot --source A --target C --algorithm bellman-ford --json
graph run shortest-path --input weighted.gml --source A --target C --algorithm astar --heuristic-key h --json
```

Defaults: `--algorithm dijkstra`, `--weight-key weight`.

## `run traversal`

```bash
graph run traversal --input dependency.dot --start WebApp --strategy bfs --json
graph run traversal --input dependency.dot --start WebApp --strategy dfs
```

Default: `--strategy bfs`.

## `run topological-sort`

```bash
graph run topological-sort --input dependency.dot --json
```

## `run components`

```bash
graph run components --input graph.dot --kind weak --json
graph run components --input graph.dot --kind strong
```

Default: `--kind weak`.

## `run cut-vertices`, `run bridges`, `run maximal-matching`

```bash
graph run cut-vertices --input undirected.dot --json
graph run bridges --input undirected.dot --json
graph run maximal-matching --input bipartite.dot --json
```

These commands operate on the undirected projection of the input graph.  
`maximal-matching` is greedy, so it returns a maximal matching, not necessarily a maximum matching.

## `run coloring`, `run resilience`

```bash
graph run coloring --input undirected.dot --json
graph run resilience --input undirected.dot --json
```

These commands operate on the undirected projection of the input graph.  
`coloring` uses deterministic greedy coloring (not guaranteed optimal).  
`resilience` reports baseline edge and vertex connectivity values.

## `run pagerank`, `run centrality`

```bash
graph run pagerank --input directed.dot --json
graph run pagerank --input directed.dot --max-iterations 2000 --damping 0.85 --tolerance 1e-9
graph run centrality --input directed.dot --json
graph run centrality --input undirected.dot --json
```

`pagerank` supports directed and undirected input and reports convergence plus iteration count.  
`centrality` reports closeness and betweenness.

## Exit codes

Exit codes are `0` for success, `1` for usage/validation errors, `2` for I/O errors, `3` for GraphML parse/support errors, `4` for algorithm execution errors, `5` for missing dependencies (for example Graphviz `dot`), and `6` for runtime failure from external tool execution.
