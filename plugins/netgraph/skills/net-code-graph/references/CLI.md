<!-- Generated from docs/CLI.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# The graph command

`graph` is a command-line tool that reads graph files, inspects, converts and draws them, runs algorithms on them, and opens them as an interactive page. It also generates standard and random graphs, and turns .NET solutions into graphs. It reads GraphML, DOT and Graph Modelling Language (GML) files, JSON Graph Format (JGF) files, and edge lists in comma-separated values (CSV) or tab-separated values (TSV). [Install](https://co-creative.github.io/netgraph/INSTALL.md) explains how to install it. The examples on this page use the sample files of the course, such as [route-map.dot](https://co-creative.github.io/netgraph/graph-theory/dot/route-map.dot) and [dependency-dag.dot](https://co-creative.github.io/netgraph/graph-theory/dot/dependency-dag.dot).

```bash
graph inspect --input route-map.dot
graph run shortest-path --input route-map.dot --source A --target F
graph view route-map.dot
```

## Commands

| Command | Does |
|---|---|
| `graph view` | Writes an interactive page for the graph and opens it in the browser. |
| `graph inspect` | Reports whether the graph is directed and how many vertices, edges and data keys it has. |
| `graph render` | Draws the graph as DOT, or as a Scalable Vector Graphics (SVG) or Portable Network Graphics (PNG) image. |
| `graph convert` | Converts the graph to GraphML, DOT, GML, JGF or a CSV edge list, keeping every attribute the target format can hold. |
| `graph generate <family>` | Writes a standard or random graph, such as a grid or an Erdős–Rényi graph, as DOT. |
| `graph import dotnet <path>` | Writes the project reference graph of a .NET solution or project. |
| `graph run <algorithm>` | Runs an algorithm and prints its answer. |
| `graph questions [<key>]` | Lists the graph questions the tool answers, or shows one with its inputs and candidate commands. |
| `graph solve <question>` | Chooses the algorithm for a question from facts about the graph, says why, runs it and checks the result. |
| `graph verify` | Checks a saved result of `graph run --verify` against its graph, without running the algorithm again. |
| `graph schema <command>` | Prints the JSON Schema of a command's `--json` output. |
| `graph mcp` | Runs a Model Context Protocol (MCP) server, so that coding agents call the tool directly. |

Every command except `generate`, `import`, `questions`, `schema` and `mcp` takes the input file with `--input`; `graph view` also accepts it as its first argument, `graph run isomorphism` takes its two files as arguments, `graph run assignment` reads a cost matrix with `--matrix` instead of a graph, and `graph import dotnet` takes the solution or project as its argument. `--input -` reads the graph from standard input, and `--input-format` names its format when it is not clear from the file name or the content. Every command except `mcp` prints one JSON object instead of text with `--json`, as [JSON output](#json-output) describes. Numbers in options are written with a dot, such as `--damping 0.9`, on every machine.

JGF files and edge lists are read like the other formats, by their extension (`.json`, `.csv` or `.tsv`) or by their content; [Reading and writing files](https://co-creative.github.io/netgraph/FILES.md) describes both formats. A table can't say whether its edges have a direction, so an edge list is read as directed unless `--undirected` is given. `--vertices` names its vertex table, a CSV file with an `id` column that adds vertex attributes and vertices without edges. Both options are usage errors on any other format, since a GraphML, DOT, GML or JGF file states its own vertices and direction; `graph run isomorphism` takes `--undirected` but not `--vertices`. The A* search of the example below reads the heuristic `h` from the vertex table that `convert` wrote:

```bash
graph run components --input project-references.csv --undirected
graph convert --input route-map.dot --to edge-list --vertices-output route-map-vertices.csv
graph run shortest-path --input route-map.csv --vertices route-map-vertices.csv --source A --target F --algorithm astar --heuristic-key h
```

```text
algorithm: astar
inputDirected: true
source: A
target: F
reachable: true
distance: 6
path: A -> B -> D -> E -> F
```

Algorithms that need an undirected graph, such as cut vertices, bridges, matching, coloring, the bipartite test, cliques, vertex cover, resilience and communities, read a directed file as undirected, with every edge usable in both directions. Shortest paths read weights from the edge attribute `weight` unless an option names another one, `max-flow` reads capacities from `capacity`, `spanning-tree` counts every edge as 1 when no edge has a weight, and `communities` uses `weight` when every edge has a number for it.

## view

```bash
graph view route-map.dot
graph view network.graphml --weight-key cost --title "Network"
graph view big.gml --output report.html --no-open
graph view huge.graphml --live
```

| Option | Meaning |
|---|---|
| `file` or `--input` | The graph file. Give one of the two. |
| `--output` | Where to write the page. Default: the input name with `.html`, next to the input. Not with `--live`. |
| `--no-open` | Write the page without opening it. |
| `--title` | The title shown on the page. |
| `--weight-key` | The edge attribute that holds the weight; it must be on every edge. Without it, the view uses `weight` when every edge has a numeric `weight`, and counts steps otherwise. |
| `--vertex-label-key` | The vertex attribute to show as its label. |
| `--live` | Serve the page from this machine instead of writing it, and compute routes on demand, so they work at any graph size. The command prints the address and runs until Ctrl+C. |
| `--renderer` | `auto` (the default), `canvas` or `webgl`. `auto` draws large graphs with the graphics card. |
| `--overlay` | A JSON result of `graph run` or `graph solve`, or `-` for standard input, to draw over the graph with its verdict. May be repeated. |
| `--highlight` | Vertices and edges to mark, separated by commas, such as `A,B->C,D--E`; `--` matches either direction. May be repeated. |

The written page is self-contained and works offline. With `--live`, the page is served from `127.0.0.1` under a random address, and routes stop working once the command ends. [Interactive graph view](https://co-creative.github.io/netgraph/VISUALIZATION.md) describes what the page can do, and [Checking a result visually](https://co-creative.github.io/netgraph/VISUALIZATION.md#checking-a-result-visually) which `run` results have an overlay.

`--view` on a `run` command or on `solve` runs the command, prints its output and then opens the viewer on the same graph with the result drawn over it. It takes `--output`, `--no-open` and `--live` as `view` does; without `--view` they are an error, and so is `--view` on a command whose result has no picture, such as `pagerank`. With `--json`, standard output keeps only the command's JSON, and the line naming the page goes to standard error.

```bash
graph run shortest-path --input route-map.dot --source A --target F --verify --view
```

## inspect, render and convert

```bash
graph inspect --input route-map.dot --json
graph render --input route-map.dot --format svg --output route-map.svg
graph render --input route-map.dot --format svg --layout msagl
graph convert --input network.graphml --output network.dot
graph convert --input network.dot --to gml
graph convert --input network.graphml --to edge-list --vertices-output network-vertices.csv
```

| Option | Commands | Meaning |
|---|---|---|
| `--format` | render | `dot` (default), `svg` or `png`. SVG and PNG need [Graphviz](https://graphviz.org/) installed, with `dot` on the `PATH`, unless `--layout msagl` is given. |
| `--layout` | render | `graphviz` (default) or `msagl`. With `msagl`, the tool lays the graph out itself with [Microsoft Automatic Graph Layout (MSAGL)](https://co-creative.github.io/netgraph/MSAGL.md) and writes SVG, so Graphviz is not needed; it takes `--format svg` only and draws vertex labels but no edge labels. |
| `--to` | convert | `dot` (default), `graphml`, `gml`, `json` or `edge-list`. Every attribute of the input is kept, except that an edge list holds only edges. It leaves out the graph's attributes, and also the vertex attributes and the vertices without edges unless `--vertices-output` is given; the tool warns on standard error when it leaves out vertices or their attributes. |
| `--vertices-output` | convert | With `--to edge-list`, also write the vertex table to this file. |
| `--output` | render, convert | The file to write. Default: the input name with the new extension (`.dot`, `.graphml`, `.gml`, `.json` or `.csv` for an edge list), next to the input. An input in the same format gets `name.out.dot` (or `.out.graphml`, `.out.gml`, `.out.json`, `.out.csv`), so the input is never overwritten. |
| `--graph-name` | render, convert | The name of the graph in DOT output. Default: `G`. |
| `--vertex-label-key`, `--edge-label-key` | render, convert | The attributes to use as vertex and edge labels in DOT output. |

## generate

```bash
graph generate grid --rows 3 --columns 4 --output grid.dot
graph generate erdos-renyi --vertices 50 --probability 0.1 --seed 7
graph generate watts-strogatz --vertices 30 --neighbors 4 --rewiring 0.2 --seed 1 --output small-world.dot
```

`graph generate <family>` builds a standard or random graph with the library's [generators](https://co-creative.github.io/netgraph/GENERATORS.md) and writes it as DOT: to the file named by `--output`, or, without it, to the console and nothing else, so that the output can be piped or redirected. The vertices are numbered from 0, and every vertex is written, also one without edges. `--graph-name` sets the name of the graph in the DOT output, `G` by default.

| Family | Options | Graph |
|---|---|---|
| `path` | `--vertices`; `--directed` | Vertices 0 to n − 1 in a line. |
| `cycle` | `--vertices`, at least 3, or 2 with `--directed`; `--directed` | A path closed back to vertex 0. |
| `complete` | `--vertices` | Every pair of vertices joined. |
| `star` | `--vertices` | Vertex 0 joined to every other vertex. |
| `grid` | `--rows`, `--columns` | The vertex in row r and column c is r · columns + c, joined to its right and lower neighbors. |
| `complete-bipartite` | `--left`, `--right` | Each of the left vertices, numbered first, joined to every right vertex. |
| `balanced-tree` | `--branching`, `--height` | A tree in which every vertex above the leaves has `--branching` children. |
| `erdos-renyi` | `--vertices`, `--probability`; `--directed`; `--seed` | Each pair of vertices joined with the given probability; with `--directed`, each ordered pair. |
| `random-dag` | `--vertices`, `--probability`; `--seed` | A directed acyclic graph: each pair gets an edge from the lower to the higher vertex with the given probability. |
| `barabasi-albert` | `--vertices`, `--edges-per-vertex`; `--seed` | Each new vertex joins `--edges-per-vertex` earlier vertices, preferring those with many edges. |
| `watts-strogatz` | `--vertices`, `--neighbors` (even), `--rewiring`; `--seed` | A ring in which every vertex is joined to its nearest `--neighbors`, with each edge moved with probability `--rewiring`. |

With `--seed`, a random family writes the same graph on every run and every machine, the same graph that the library builds from that seed. A value out of range, such as a probability above 1 or an odd number of neighbors, is a usage error that names the option.

## run

```bash
graph run shortest-path --input route-map.dot --source A --target F --algorithm astar --heuristic-key h
graph run k-shortest-paths --input route-map.dot --source A --target F --k 3
graph run traversal --input dependency-dag.dot --start Domain --reverse
graph run components --input walks-and-cycles.dot --kind strong --json
graph run transitive-reduction --input dependency-dag.dot
graph run pagerank --input social-network.dot --damping 0.9
graph run isomorphism first.dot second.graphml
graph run communities --input social-network.dot --algorithm leiden --seed 7
graph run bipartite --input matching-bipartite.dot --verify
graph run max-flow --input flow-network.dot --source Warehouse --target Store
graph run spanning-tree --input city-routes.dot --algorithm prim
graph run bipartite-matching --input matching-bipartite.dot --json
graph run all-pairs --input route-map.dot --algorithm johnson
graph run assignment --matrix workers-jobs.csv --maximize
```

| Command | Options | Answer |
|---|---|---|
| `shortest-path` | `--source`, `--target`; `--algorithm` `dijkstra` (default), `bidirectional`, `bellman-ford` or `astar`; `--weight-key` (default `weight`); `--heuristic-key`, the vertex attribute with the A* estimate | The cheapest path and its cost. |
| `k-shortest-paths` | `--source`, `--target`; `--k` (default 3), the number of paths; `--weight-key` (default `weight`) | Up to `k` loopless paths, cheapest first, each with its cost (Yen's algorithm). An undirected input is searched as undirected. |
| `traversal` | `--start`; `--strategy` `bfs` (default) or `dfs`; `--reverse` to follow edges backwards | The vertices in visit order. |
| `topological-sort` | | An order in which every edge points forward, or the vertices on and behind a cycle. |
| `components` | `--kind` `weak` (default) or `strong` | The connected components. |
| `condensation` | | The strongly connected components, in topological order, and the edges between them with the number of original edges each stands for. |
| `merge-paths` | `--keep-key`, the vertex attribute that is `true` or `1` on the vertices to keep | The kept vertices, and an edge for every path between them that passes only hidden vertices, with the edges of the path. |
| `transitive-closure` | | An edge for every pair of vertices joined by a path; edges the graph does not have are marked as added. |
| `transitive-reduction` | | The fewest edges of a directed acyclic graph that keep the same reachability, and the edges left out. A cycle is an algorithm error (exit code 4). |
| `eulerian` | | Whether a walk uses every edge exactly once and, if it also returns to its start, a circuit; the walk itself. A directed input is walked along its arrows. |
| `trail-cover` | | The fewest walks that together use every edge exactly once. A directed input is walked along its arrows. |
| `cliques` | `--maximum` for only a largest clique | The maximal cliques, largest first, each sorted by vertex name. |
| `vertex-cover` | | A vertex cover at most twice the size of the smallest. |
| `tour` | `--start`; `--weight-key`, the edge attribute with a non-negative length (default: every edge 1) | A short closed tour through every vertex of the undirected projection: nearest neighbor improved by 2-opt. A disconnected graph is an algorithm error. |
| `bisection` | `--seed`; `--weight-key` | Two halves of the undirected projection with a small cut, by Kernighan–Lin. |
| `lowest-common-ancestor` | `--root`, `--first`, `--second` | The deepest vertex with both vertices below it, in the tree below the root (edges from parent to child in a directed file). A graph that is not a tree below the root is an algorithm error. |
| `random-walk` | `--start`; `--steps` (default 10); `--seed`; `--weight-key`, the edge attribute with a non-negative weight (default: every edge equally likely); `--vanishing-factor`, from 0 to 1, by which an edge loses weight when it is taken; `--round-robin` to take the edges of a vertex in turn | The visited vertices. The walk stops early at a vertex with no edge to take. |
| `cut-vertices`, `bridges` | | The vertices and the edges whose loss disconnects the graph. Parallel edges back each other up, so they are never bridges. |
| `maximal-matching` | | A greedy matching: maximal, not necessarily maximum. For a maximum matching of a bipartite graph, use `bipartite-matching`. |
| `bipartite-matching` | `--left-key`, the vertex attribute that is `true` or `1` on the left side (default: the sides of the bipartite test) | A maximum matching (Hopcroft–Karp), the two sides, and a vertex cover of the same size, which proves that no matching is larger. A graph with an odd cycle has no two sides: an algorithm error whose hint names the cycle. |
| `max-flow` | `--source`, `--target`; `--capacity-key` (default `capacity`), the edge attribute with a non-negative capacity | The maximum flow from the source to the target of a directed graph (Edmonds–Karp), the flow on each edge that carries some, and a minimum cut: its two sides and the edges between them. An undirected file is an algorithm error; write each edge in both directions. |
| `spanning-tree` | `--algorithm` `kruskal` (default) or `prim`; `--weight-key` (default `weight`; every edge weighs 1 when no edge has it) | A minimum spanning forest of the undirected projection: its edges, their total weight, the number of components, and whether it is a single tree. |
| `random-tree` | `--seed`; `--weight-key`, the edge attribute with a non-negative weight (default: every tree equally likely) | A random spanning tree of every component of the undirected projection. |
| `all-pairs` | `--algorithm` `floyd-warshall` (default) or `johnson`; `--weight-key` (default `weight`); `--max-vertices` (default 500) | The distance between every pair of vertices, a row per vertex, or a negative cycle (Floyd–Warshall; Johnson stops with an algorithm error). A graph with more vertices than `--max-vertices` is a usage error, because the answer grows with the square of the vertex count; ask `shortest-path` for one pair instead. |
| `assignment` | `--matrix`, a cost matrix in comma-separated values (CSV), or `-` for standard input; `--maximize` for the highest total instead of the lowest | A column for each row, every column used at most once, at the lowest total cost (Hungarian algorithm), with the row and column prices that prove the total optimal. |
| `coloring` | | A greedy coloring and the number of colors it uses. |
| `minimum-coloring` | `--time-limit` in seconds (default 10); `--max-steps` | The fewest colors, or the best coloring when a limit is reached, with a lower bound and a clique ([Exact answers](https://co-creative.github.io/netgraph/EXACT_ANSWERS.md)). |
| `hamiltonian-cycle` | `--time-limit` (default 10); `--max-steps` | A cycle through every vertex exactly once: `status` is `found`, `none` or, when a limit is reached, `undecided`. A directed input is walked along its arrows. |
| `optimal-tour` | `--weight-key`, as for `tour`; `--time-limit` (default 10); `--max-steps` | The shortest closed tour through every vertex of the undirected projection, or the best one when a limit is reached, with a lower bound. |
| `bipartite` | | Whether the vertices split into two sides with every edge between them: the two sides, or a cycle of odd length that proves no split exists. |
| `resilience` | | Whether the graph is connected, and its edge and vertex connectivity. |
| `pagerank` | `--damping` (default 0.85), `--max-iterations` (default 1000), `--tolerance` (default 10⁻⁸) | A score per vertex, whether it converged and after how many rounds. |
| `centrality` | | Closeness and betweenness per vertex. |
| `isomorphism <first> <second>` | Two graph files instead of `--input`, both directed or both undirected | Whether the graphs are the same up to renaming their vertices, and the mapping from the first file's vertices to the second's. Graphs that differ are an answer, not an error: the exit code is 0. |
| `communities` | `--algorithm` `louvain` (default), `leiden` or `label-propagation`; `--resolution` (default 1); `--seed`; `--weight-key`, the edge attribute with a non-negative weight (default: `weight` when every edge has a number for it, otherwise every edge weighs 1) | The communities, each sorted by vertex name, and their modularity. |

`assignment` reads a table, not a graph. The first line of the CSV file names the columns, after a first cell that is ignored, and each further line holds a row name followed by one number per column, such as [workers-jobs.csv](https://co-creative.github.io/netgraph/data/workers-jobs.csv), whose rows are workers and whose columns are jobs. Cells follow the usual CSV rules: a name with a comma, a quote or a line break is written in double quotes, with a quote inside doubled. A cell that is empty or not a number is a parse error (exit code 3) that names its row, its column and its line.

```bash
graph run assignment --matrix workers-jobs.csv
```

```text
objective: minimize
rows: 3
columns: 4
totalCost: 9
assign: ann -> paint (4)
assign: ben -> plumb (3)
assign: cleo -> wire (2)
```

The [algorithm catalog](https://co-creative.github.io/netgraph/ALGORITHMS.md) describes every algorithm in detail.

### Checking an answer

`--verify` on `shortest-path`, `all-pairs`, `topological-sort`, `components`, `maximal-matching`, `bipartite-matching`, `coloring`, `minimum-coloring`, `isomorphism`, `bipartite`, `max-flow`, `spanning-tree` and `assignment` checks the answer with a certificate, the evidence that proves it, and ends the text output with one line such as `verification: valid (optimal)`. With `--json`, the object gains `certificate`, the evidence with edges written as edge references, and `verification`, with `valid`, the `claim` (`optimal`, `feasible`, `witnessed` or `unverifiable`) and the `violations` found. `astar` and `bidirectional` return only a path, so their certificate comes from a full Dijkstra run from the source, and a path whose cost differs from the certified distance is a `path-cost` violation. A certificate that fails doesn't change the exit code; on the other `run` commands `--verify` is a usage error. [Checking results](https://co-creative.github.io/netgraph/CHECKING_RESULTS.md#on-the-command-line) shows the output and explains each claim.

`graph verify` checks a result that was saved earlier, or that another program or agent produced, without running the algorithm again. It reads the graph with `--input` and the JSON result with `--payload`, rebuilds the answer from the result's `certificate` and checks it against the graph. It ignores the result's own `verification`, so a result whose verdict was edited still fails. Give it the `--weight-key` or `--capacity-key` that the run used, when they were not the defaults. It checks the results of `shortest-path`, `all-pairs`, `topological-sort`, `components`, `maximal-matching`, `bipartite-matching`, `coloring`, `minimum-coloring`, `bipartite`, `max-flow` and `spanning-tree` that were written with `--verify --json`; `isomorphism` and `assignment` take inputs other than one graph and are checked with `--verify` only. In the result below, the distance of D was changed from 4 to 3:

```bash
graph run shortest-path --input route-map.dot --source A --target F --verify --json > path.json
graph verify --input route-map.dot --payload path.json
```

```text
verifiedCommand: run shortest-path
verification: invalid (optimal), 3 violations: The parent edge B -> D is not tight: d(D) = 3, but d(B) + w = 2 + 2 = 4.
```

The unchanged result prints `verification: valid (optimal)`. As with `--verify`, an invalid result does not change the exit code; with `--json` the object holds `verifiedCommand` and the `verification`. A result without a certificate, such as one written without `--verify`, the result of another command or the output of `graph solve`, is a usage error whose hint says what to check instead: for `solve`, the command in its `choice.runCommand`, run with `--verify`.

## questions and solve

`graph questions` lists the graph questions the tool answers, each with a key such as `shortest-path` and a title, and `graph questions <key>` shows one question in full: the practical problems it answers, its inputs, the graphs it applies to, the `graph run` commands that can answer it and the pages that explain it. The same catalogue is published as [questions.json](https://co-creative.github.io/netgraph/questions.json), so an agent or a script can read it without the tool, and [Typical graph problems](https://co-creative.github.io/netgraph/PROBLEMS.md) shows the key of each problem's question.

```bash
graph questions
graph questions shortest-path --json
```

`graph solve <question>` answers a question in one step. It measures the facts about the graph that the question's rules use, such as whether an edge weight is negative or whether the graph is bipartite, chooses the algorithm by a fixed rule, gives the reasons for the choice and a reason for each candidate it rejects, then runs the equivalent `graph run` command and checks its result with `--verify` where the command has a checker. The question's inputs are options with the same names as on `graph run`, such as `--source` and `--target`; an option the question does not take, or a required one that is missing, is a usage error whose hint names `graph questions <key>`.

```bash
graph solve shortest-path --input route-map.dot --source A --target F
```

```text
question: shortest-path
facts: directed=true, vertices=6, edges=9, weighted=true, hasNegativeWeights=false, hasHeuristic=false
algorithm: dijkstra
reason: No edge has a negative 'weight', so Dijkstra finds the shortest path.
rejected: bellman-ford: Bellman–Ford is for negative weights, and no edge has a negative 'weight'.
rejected: astar: A* needs a distance estimate on every vertex, named with --heuristic-key.
rejected: bidirectional: Bidirectional search finds the same distance; the rule keeps Dijkstra when no fact calls for another algorithm.
run: graph run shortest-path --input route-map.dot --source A --target F --algorithm dijkstra
algorithm: dijkstra
inputDirected: true
source: A
target: F
reachable: true
distance: 6
path: A -> B -> D -> E -> F
verification: valid (optimal)
```

The lines after `run:` are the output of that command line, which `solve` runs in the same process, so running it yourself gives the same answer. `--explain-only` stops after the choice, and `--no-verify` skips the check. A question that applies only to directed graphs, such as `order`, is an algorithm error (exit code 4) on an undirected graph, and when the chosen command fails, for example a shortest path on edges without a weight, its error is the error of `solve`, with the same exit code.

With `--json`, the object holds the `question`; the `facts` that were measured (`directed`, `vertexCount` and `edgeCount` always, and `weighted`, `hasNegativeWeights`, `isAcyclic`, `isBipartite`, `hasHeuristic` or `density` where a rule asked for them); the `choice`, with the `algorithm`, the `reasons` and the `runCommand`; the `rejected` candidates, each with its `algorithm` and `reason`; the `result`, which is exactly what `runCommand` prints with `--json` without its `schemaVersion` and `command`; the `verification` of the result, or `null` when the command has no checker; and `links`, with the `docs` pages and, when the input is one of the samples of this site, a `playground` link that opens the same question there. With `--explain-only`, `result` and `verification` are `null`. Adding `--verify` to `runCommand` gives the certificate as well.

The rules choose between candidates by facts alone, so the same graph always gets the same choice. Their thresholds come from the usual complexity crossovers; they make no claim about speed on a particular machine.

| Question | Rule |
|---|---|
| `shortest-path` | Bellman–Ford when an edge weight is negative; A* when no weight is negative and every vertex has a number for `--heuristic-key`; Dijkstra otherwise. |
| `matching` | Hopcroft–Karp (`run bipartite-matching`) when the graph is bipartite; otherwise the greedy matching (`run maximal-matching`), which is maximal but not necessarily maximum. |
| `spanning-tree` | Kruskal when the graph has at most V·log₂V edges for V vertices; Prim otherwise. |
| `all-pairs` | Floyd–Warshall when the density, the share of possible edges the graph has, is 0.25 or more; Johnson otherwise. |
| `order` | Topological sort. On a graph with a cycle the reason says that no order exists, and the result lists the vertices on or behind the cycle. Each vertex comes before the vertices its edges point to, so when edges point from a dependent to what it depends on, the build order is the order read backwards. |
| `components` | Weak components, which ignore the edge directions; strong components are the `cycles` question. |
| `reachability` | Breadth-first search; depth-first order is the `depth-first-order` question. |
| `critical-points` | Cut vertices; `graph run bridges` lists the critical links. |
| `communities` | Louvain, the method of `graph run communities` and of the graph view; `--algorithm leiden` on `graph run communities` refines each community so that it is connected. |

Every other question has one command, which `graph questions <key>` names.

## mcp

`graph mcp` runs a Model Context Protocol (MCP) server, the interface through which agent hosts such as Claude Code and Visual Studio Code call local tools. The host starts the server and talks to it over standard input and output, until it closes standard input; the server writes protocol messages to standard output and one line about its settings to standard error. A person does not run it by hand: [The graph MCP server](https://co-creative.github.io/netgraph/MCP.md) shows how to register it with a host.

```bash
graph mcp --root . --max-vertices 50000 --timeout 10
```

The server offers one tool per command, and each returns the JSON object that the command prints with `--json`, errors included: `questions`, `inspect`, `solve`, `run` (with the algorithm and its options), `verify`, `convert`, `generate`, `schema` and `view`. A tool takes the graph as text, in any format the tool reads, or as the path of a file. It also offers this page, the question catalogue, the JSON schemas and [Checking results](https://co-creative.github.io/netgraph/CHECKING_RESULTS.md) as resources, and a prompt, `analyze-graph`, that walks an agent through choosing a question, solving it and checking the answer.

| Option | Default | Does |
|---|---|---|
| `--root <dir>` | `.` | The directory the server may read graphs from. A path outside it, through `..` or through a link, is refused before anything is read. |
| `--allow-write` | off | Offers the `view` tool, which writes HTML pages under the root and never overwrites a file unless the call asks for it. Without the option, the server writes nothing. |
| `--max-vertices <n>` | 100000 | The most vertices a graph may have. A larger graph is refused before any algorithm runs. |
| `--timeout <seconds>` | 30 | The most time one call may take. A longer call returns an error with the code `runtime-error` that names the limit. |

## Graphs from .NET solutions

`graph import dotnet` reads a .NET solution (`.sln` or `.slnx`) or a project (`.csproj`, `.fsproj` or `.vbproj`) and writes its project reference graph: a vertex for every project and an edge from each project to every project it references. Given a project, it follows the references to every project they reach. With `--packages`, every `PackageReference` also becomes an edge to a package vertex. The graph goes to standard output as DOT, so it can be piped into any other command, or to the file that `--output` names, in the format that `--to` names.

```bash
graph import dotnet Net.Code.Graph.slnx
graph import dotnet src/Shop.Web/Shop.Web.csproj --packages --to json --output shop.json
graph import dotnet Net.Code.Graph.slnx --to edge-list --vertices-output projects.csv --output references.csv
```

| Option | Meaning |
|---|---|
| `path` | The solution or project file. |
| `--packages` | Add a vertex for every referenced package and an edge to it, with the package version. |
| `--to` | `dot` (default), `graphml`, `gml`, `json` or `edge-list`. |
| `--output` | The file to write. Default: standard output. |
| `--vertices-output` | With `--to edge-list`, also write the vertex table with the project attributes. |
| `--json` | Write one JSON object with the `format` and `text` of the graph, `vertexCount`, `edgeCount`, `projectCount`, `packageCount`, `outputPath` and `warnings`. |

A project vertex is named by its file name without extension, or by its path relative to the solution where two projects share a file name. It has the attributes `kind` (`project`), `path`, `targetFrameworks`, `outputType`, `isPackable` and `isTest`, except those the import can't work out, which are left out, as the table below explains. A package vertex is named by its package id and has `kind` (`package`) and `version`. Every edge has a `kind`, `project` or `package`, and an edge to a package also has the `version`. This library's own solution gives the edge list that is also the sample [project-references.csv](https://co-creative.github.io/netgraph/graph-theory/dot/project-references.csv); the warning that the edge list leaves out the project attributes goes to standard error:

```bash
graph import dotnet Net.Code.Graph.slnx --to edge-list
```

```text
source,target,kind
Net.Code.Graph.Benchmarks,Net.Code.Graph,project
Net.Code.Graph.Msagl,Net.Code.Graph,project
Net.Code.Graph.Playground,Net.Code.Graph,project
Net.Code.Graph.Playground,Net.Code.Graph.Visualization,project
Net.Code.Graph.Site,Net.Code.Graph,project
Net.Code.Graph.Site,Net.Code.Graph.Visualization,project
Net.Code.Graph.Tool,Net.Code.Graph,project
Net.Code.Graph.Tool,Net.Code.Graph.Msagl,project
Net.Code.Graph.Tool,Net.Code.Graph.Visualization,project
Net.Code.Graph.UnitTests,Net.Code.Graph.Msagl,project
Net.Code.Graph.UnitTests,Net.Code.Graph.Playground,project
Net.Code.Graph.UnitTests,Net.Code.Graph.Site,project
Net.Code.Graph.UnitTests,Net.Code.Graph.Tool,project
Net.Code.Graph.UnitTests,Net.Code.Graph.Visualization,project
Net.Code.Graph.UnitTests,Net.Code.Graph,project
Net.Code.Graph.Visualization,Net.Code.Graph,project
```

### What the import reads

The import reads the files as Extensible Markup Language (XML). It runs no MSBuild evaluation and no package restore, so it is fast and works on a solution that doesn't build. The price is that it sees what the files say, not what MSBuild would compute from them. Whatever it can't work out, it reports as a warning, on standard error or in `warnings` with `--json`, and it never guesses. The table lists what is and isn't evaluated.

| Part of the build | How the import handles it |
|---|---|
| Projects of a solution | Every `.csproj`, `.fsproj` and `.vbproj` the `.sln` or `.slnx` lists. Solution folders are skipped; another kind of project is left out with a warning. |
| `ProjectReference` items | Followed to the referenced project, which is read too. A reference whose path can't be resolved, or whose file is missing, stays in the graph as a vertex with `missing` set to `true`, with a warning. |
| Conditions on items | Not evaluated. A `ProjectReference` or `PackageReference` with a `Condition` is included, with a warning that quotes the condition, because leaving it out could hide a dependency. |
| Properties | `$(Name)` is expanded with the properties of the nearest `Directory.Build.props` and of the project, and with `MSBuildThisFileDirectory`, `MSBuildProjectDirectory` and `MSBuildProjectName`. A value that needs any other property is left out, with a warning. |
| Conditional properties | `TargetFramework`, `OutputType` and `IsPackable` set only under a condition are left out, with a warning; a conditional `TargetFrameworks` is left out too. Other conditional properties don't affect the graph and are not reported. |
| SDK defaults | Without `OutputType` or `IsPackable`, a project of `Microsoft.NET.Sdk` or `Microsoft.NET.Sdk.Razor` is a packable library, and one of `Microsoft.NET.Sdk.Web`, `Microsoft.NET.Sdk.BlazorWebAssembly` or `Microsoft.NET.Sdk.Worker` an executable whose `isPackable` is left out. For any other SDK both attributes are left out. A project that sets `IsTestProject` or references `Microsoft.NET.Test.Sdk` is a test project and not packable. |
| Package versions | With `--packages`: the item's `Version` or `VersionOverride`, else the central version from the nearest `Directory.Packages.props`, else `unknown`. |
| Imports and targets | `<Import>` elements are not read and are reported, except an import of `Directory.Packages.props`, which the import finds on its own. `.targets` files and properties that tasks compute are not evaluated. |
| Transitive packages | Not listed: only the packages a project references itself, since NuGet restore does not run. |

For a project with a reference that counts only in Release builds, to a project that is not on disk, the warnings read:

```text
warning: src/Shop.Orders/Shop.Orders.csproj: <ProjectReference Include="..\Shop.Payments\Shop.Payments.csproj"> is included without evaluating its condition "'$(Configuration)' == 'Release'".
warning: src/Shop.Orders/Shop.Orders.csproj: The project 'src/Shop.Payments/Shop.Payments.csproj' was not found; it is kept as a missing project.
```

A solution file that is not well-formed XML is a parse error (exit code 3), and a path that does not exist, or a file of another kind, is a usage error (exit code 1).

### Build order

An edge points from a project to a project it references, so `A -> B` reads "A depends on B". A topological order puts the source of every edge before its target. It therefore lists the projects that others depend on last, and the build order is the topological order reversed: a project builds after everything it references. On this library's own solution:

```bash
graph import dotnet Net.Code.Graph.slnx | graph run topological-sort --input -
```

```text
hasCycle: false
orderCount: 8
order: Net.Code.Graph.Benchmarks -> Net.Code.Graph.UnitTests -> Net.Code.Graph.Playground -> Net.Code.Graph.Site -> Net.Code.Graph.Tool -> Net.Code.Graph.Msagl -> Net.Code.Graph.Visualization -> Net.Code.Graph
```

Read from right to left, `Net.Code.Graph` builds first and `Net.Code.Graph.Benchmarks` last. In PowerShell, two more lines print the build order:

```powershell
$result = graph import dotnet Net.Code.Graph.slnx | graph run topological-sort --input - --json | ConvertFrom-Json
[array]::Reverse($result.order)
$result.order
```

```text
Net.Code.Graph
Net.Code.Graph.Visualization
Net.Code.Graph.Msagl
Net.Code.Graph.Tool
Net.Code.Graph.Site
Net.Code.Graph.Playground
Net.Code.Graph.UnitTests
Net.Code.Graph.Benchmarks
```

A cycle of project references has no build order. `hasCycle` is then `true` and `cycleVertices` names the projects on and behind the cycle, so the check of [In a build pipeline](#in-a-build-pipeline) works on an imported solution too, and `graph run components --kind strong` lists each cycle as a component of more than one project. The sample [project-references.csv](https://co-creative.github.io/netgraph/graph-theory/dot/project-references.csv) gives the same order with `graph run topological-sort --input project-references.csv`, and opens in the [playground](https://co-creative.github.io/netgraph/playground/?sample=project-references&ask=order) with the topological order asked.

## In a build pipeline

With `--json`, every `run` command is a building block for a check. A dependency graph with a cycle has no valid build order, so a pipeline can refuse to continue when one appears:

```powershell tab="PowerShell"
$order = graph run topological-sort --input dependency-dag.dot --json | ConvertFrom-Json
if ($order.hasCycle) { throw "Dependency cycle through $($order.cycleVertices -join ', ')." }
```

```bash tab="Bash"
graph run topological-sort --input dependency-dag.dot --json | jq -e '.hasCycle == false' > /dev/null \
  || { echo "Dependency cycle found." >&2; exit 1; }
```

The tool also exits with a non-zero code when it cannot read a file or a command fails, so a malformed graph stops the pipeline too.

## JSON output

With `--json`, every command writes exactly one JSON object to standard output and nothing else (`graph mcp`, which speaks the MCP protocol there, has no `--json`); progress messages, such as those of a live view, go to standard error. The object starts with two fields that every command writes: `schemaVersion`, the version of the output contract, which is `1`, and `command`, the command that wrote it, such as `"run shortest-path"`. The fields after them are the command's answer. `inspect` and the `run` commands keep the fields they had in 1.0.0, so a script that reads `.hasCycle` keeps working. `generate` and `convert` return the graph text with its `format`, `vertexCount`, `edgeCount` and the `outputPath` they wrote, or `null` when they wrote no file. `render` returns the `outputPath` it wrote, and `view` the `outputPath` of the page, or the `url` of a live view. With `--verify`, the `run` commands that have a checker add `certificate` and `verification` ([Checking an answer](#checking-an-answer)).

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

The output is deterministic: the same input and options give byte-identical output on every run. Lists keep the order of the algorithm, which the library fixes, and maps, such as the scores of `pagerank`, are written with their keys sorted. A field that refers to one edge of the input and was added after 1.0.0 writes it as `{ "source": "a", "target": "b", "index": 1 }`, where `index` is the edge's position in the input file, counted from 0, so that two parallel edges stay apart.

Each command's output has a JSON Schema (draft 2020-12), published with this site under [schemas/v1](https://co-creative.github.io/netgraph/schemas/v1/run-shortest-path.json), one file per command, such as `run-shortest-path.json`, and `error.json` for failures. `graph schema` prints the same schemas:

```bash
graph schema run shortest-path
graph schema --list
```

Within version 1, which covers every 1.x release of the tool, fields are only added. A field is never removed, renamed, retyped or given another meaning without a new `schemaVersion`, and the schemas allow fields they don't list, so a consumer must ignore fields it does not know. A version 2 would come only with a major version of the tool, which would still answer in version 1 for one more major version.

When a command fails with `--json`, the object holds `error` instead of the answer: its `code`, one of `usage-error`, `io-error`, `graph-parse-error`, `algorithm-error`, `dependency-missing` and `runtime-error`; the `exitCode` the process exits with; the `message`, which also goes to standard error as without `--json`; and a `hint` that names the next step, or `null` where the tool knows none. A parse error adds a `location` with the `line`, and the `column` where the reader knows it.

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

A graph that a script builds in memory needs no temporary file: `--input -` reads it from standard input, as UTF-8 like a file. The format is detected from the content, and `--input-format graphml`, `dot`, `gml`, `json` or `edge-list` names it where detection fails, which is then a usage error with that hint. Reading standard input, `convert` without `--output` prints the converted graph, and `render` and `view` need `--output`, since there is no input file name to derive one from.

```bash
echo "digraph { a -> b }" | graph run topological-sort --input - --json
```

## Exit codes

| Code | Meaning |
|---|---|
| 0 | Success. |
| 1 | The command is unknown, a required option is missing or has an invalid value, the input file does not exist, the format of standard input cannot be detected, or the graph is larger than `all-pairs --max-vertices` allows. |
| 2 | A file exists but cannot be read, or the output cannot be written. |
| 3 | The input cannot be parsed, or uses a feature the reader does not support; for `assignment`, a cell of the matrix is empty or not a number. |
| 4 | The algorithm cannot run on this input: a vertex is missing, an edge lacks a numeric weight or capacity, or the graph is of the wrong kind, such as an undirected file for `topological-sort` or `max-flow`, a graph with an odd cycle for `bipartite-matching`, or a directed and an undirected file for `isomorphism`. |
| 5 | A required program is missing, such as Graphviz `dot` for SVG and PNG. |
| 6 | An external program failed. |
| 129 | Help was shown, or the command line has an unknown option. |

Typed without a command, `graph`, `graph run`, `graph generate` and `graph import` list their commands and exit with 0.

## Response files

A response file holds the words of a command line, so a long command can be kept in a file and reused. Write the words on one or more lines, quote paths that contain spaces, and pass the file with `@`:

```text
run topological-sort --input dependency-dag.dot --json
```

```bash
graph @args.rsp
```

The tool reads `graph @args.rsp` exactly as the command typed in full. Words after the file name are added to it, so `graph @args.rsp --json` works too. A word that starts with `@` but names no file, such as `--graph-name @G`, stays a plain value.

## Shell completion

The tool completes commands, options and their values in the shell through `dotnet-suggest`, the completion helper of System.CommandLine, the command-line library the tool uses. Install it once as a global tool:

```bash
dotnet tool install --global dotnet-suggest
```

Then add its shell script to your shell profile, as the [System.CommandLine documentation](https://learn.microsoft.com/dotnet/standard/commandline/how-to-enable-tab-completion) describes for PowerShell, Bash and Zsh, and register the `graph` executable with `dotnet-suggest`. A global tool is installed in the `.dotnet/tools` folder of your home folder:

```powershell tab="PowerShell"
dotnet-suggest register --command-path "$HOME\.dotnet\tools\graph.exe"
```

```bash tab="Bash"
dotnet-suggest register --command-path "$HOME/.dotnet/tools/graph"
```

After a new shell starts, `graph run topo` followed by Tab completes to `graph run topological-sort`.
