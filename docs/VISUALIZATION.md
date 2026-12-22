# Interactive graph view

`graph view` turns a graph file into an interactive page and opens it in your browser. Use it to see how a graph is shaped, check what an algorithm returns on your own data, or share a picture of a dependency problem with your team.

```bash
graph view city-routes.dot
```

The command reads GraphML, DOT, GML, JSON Graph Format or an edge list, writes `city-routes.html` next to the input and opens it. [city-routes.dot](graph-theory/dot/city-routes.dot), the rail network of the course, is a good file to start with. The page is one self-contained file: it needs no network access, no installation and no server, so you can attach it to a ticket or open it on another machine.

![A route between two services, drawn over the shortest-path tree of the selected vertex](images/graph-view-route.png)

## What you can do in the view

When the page opens, the vertices spread out from the center and settle into a force-directed layout. Click a vertex to select it. An animation then highlights its shortest-path tree, vertex by vertex in order of distance from the selected vertex. Vertices that cannot be reached stay unhighlighted, and the inspector on the right shows how many vertices the selection reaches. With a vertex selected, click a second vertex to see the cheapest route between them, with its cost and the vertices along the way. If there is no route, the route bar says so and explains why.

![The shortest-path tree of one vertex being highlighted](images/graph-view-wave.png)

The rail on the left switches between views, each backed by a Net.Code.Graph algorithm:

| View | What it shows | Algorithm |
|---|---|---|
| Structure | Vertex size by degree | — |
| Components | One color per (weakly) connected component | Breadth-first search |
| Cycles | Strongly connected components that contain a cycle | `StronglyConnectedComponents` |
| Influence | Size and warmth by PageRank | `PageRank` |
| Weak points | Cut vertices and bridges, whose removal splits the graph | `ArticulationPoints`, `Bridges` |
| Layers | A layered drawing in topological order (directed acyclic graphs only) | `TopologicalSort` |
| Spanning tree | The minimum spanning tree or forest and its total weight | `KruskalMinimumSpanningForest` |
| Coloring | A proper vertex coloring | `GreedyColoring` |
| Communities | Groups of vertices more connected to each other than to the rest, and their modularity; the weights count when none is negative | `Louvain` |

Drag a vertex to move it, drag the background to pan and use the wheel to zoom. Press `/` to find a vertex by name, `1` to `9` to switch views, `F` to fit the graph, `Esc` to clear the selection and `?` for the list of controls. "Save image" downloads the current view as a PNG.

## Options

| Option | Meaning |
|---|---|
| `--input <file>` | The graph file, as for the other `graph` commands. Use it instead of the positional argument, not with it. |
| `--output <file>` | Where to write the page. Defaults to the input path with an `.html` extension. Not with `--live`. |
| `--no-open` | Write the page without starting a browser. |
| `--title <text>` | The page title. Defaults to the input file name. |
| `--weight-key <key>` | The edge attribute that holds the weight. Without it, the view uses `weight` when every edge has a numeric `weight`, and counts steps otherwise. |
| `--vertex-label-key <key>` | The vertex attribute to show as its label (GraphML data keys). |
| `--live` | Serve the page from this machine and compute routes on demand instead of writing a file; see [Live mode](#live-mode). |
| `--renderer <name>` | `auto` (the default), `canvas` or `webgl`. `auto` draws with WebGL from 2,500 vertices plus edges on. |
| `--overlay <file>` | A JSON result of `graph run` or `graph solve` to draw over the graph, or `-` for standard input; may be repeated. See [Checking a result visually](#checking-a-result-visually). |
| `--highlight <items>` | Vertices and edges to mark by hand, such as `A,B->C,D--E`; may be repeated. |

## Live mode

A written page carries every route it can show, which limits routes to small graphs (see below). With `--live`, `graph view` serves the page itself and computes each route when you ask for it, so clicking a vertex sends its wave and shows routes at any size:

```bash
graph view huge.graphml --live
```

The command prints an address such as `http://127.0.0.1:52817/3f9c.../`, opens it and keeps running until you press Ctrl+C. Each click asks the command for the shortest-path tree of the clicked vertex, which Net.Code.Graph computes with Dijkstra, or with Bellman-Ford when a directed graph has a negative weight, using the same weights as a written page. The server listens on `127.0.0.1` only, so other machines cannot reach it, and answers only under the random part of the address, so other pages open in the browser cannot query it. Once the command stops, the page still shows the graph and every view, but a click can no longer compute routes and the inspector says so.

A written page is still the default because it needs nothing running: it can be attached to a ticket or opened on another machine. [Decision record 0013](../dev/decisions/0013-live-graph-view.md) explains the trade-off.

## Checking a result visually

An algorithm's answer is easier to check on the graph than in a list of names. `graph view --overlay` draws a result that `graph run` or `graph solve` wrote with `--json` over the graph it was computed on: the path that was found, the minimum cut behind a flow value, the cycle that blocks a build order, or the two sides of a bipartite graph. Each overlay becomes a view of its own in the rail on the left, named after the command, and the page opens on it. The marked vertices and edges are drawn over the dimmed graph, groups such as the sides of a cut get a color each, and labels such as the distance from the source appear next to their vertices.

```bash
graph run shortest-path --input route-map.dot --source A --target F --verify --json > path.json
graph view route-map.dot --overlay path.json
```

When the result was checked with `--verify`, the legend shows its verdict. A result whose certificate holds gets a badge with what it proves, such as "verified: optimal"; a result whose check failed lists the violations and draws the vertices and edges they name in red. The page shows the verdict it was given and does not check anything itself. `--overlay -` reads the result from standard input, so a pipe works too, and `--overlay` can be given several times, for example to compare two paths; a name used twice gets a number, as in `shortest-path-2`.

`--view` on a `run` command, or on `graph solve`, does both steps at once: it runs the command, prints its usual output and then opens the page with the result. It takes the `--output`, `--no-open` and `--live` options of `graph view`. With `--json`, standard output keeps only the command's JSON and the line naming the page goes to standard error.

```bash
graph solve order --input walks-and-cycles.dot --view
```

On the walks-and-cycles sample there is no build order, so the page opens on the cycle that `solve` found, with the badge "verified: witnessed". `--highlight` marks vertices and edges without running anything first: `graph view route-map.dot --highlight "A->B,B->D"` marks two edges and their ends, and an edge written `A--B` matches either direction. A vertex or edge that the graph doesn't contain is an error that names it.

Overlays exist for `shortest-path`, `k-shortest-paths`, `traversal`, `topological-sort`, `components`, `cut-vertices`, `bridges`, `maximal-matching`, `coloring`, `minimum-coloring`, `communities`, `bipartite`, `cliques`, `vertex-cover`, `tour`, `optimal-tour`, `bisection`, `eulerian`, `hamiltonian-cycle`, `condensation`, `transitive-reduction`, `lowest-common-ancestor`, `random-tree`, `random-walk`, `max-flow`, `spanning-tree` and `bipartite-matching`. The other commands, such as `pagerank` or `all-pairs`, answer with numbers or tables rather than parts of the graph, and the error for them lists the commands above. Edges are found by their position in the input file, so parallel edges stay apart; output fields from 1.0.0 that give only the two ends of an edge mark every edge between them. A result that names a vertex or edge the input doesn't have is an error, since it was most likely written for another file.

In C#, `GraphViewOptions.Overlays` takes a list of `GraphOverlay` objects, and factories build them from the library's results: `FromPath`, `FromCycle`, `FromMaxFlow`, `FromPartition`, `FromSpanningForest` and `FromVerification`.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Visualization;

var graph = Graph.CreateDirected<string, Road>(
[
    new("depot", "north", 4),
    new("depot", "east", 2),
    new("east", "north", 1),
    new("north", "harbour", 5),
]);

var route = graph.ShortestPath("depot", "harbour", road => road.Km)!;
var flow = graph.EdmondsKarpMaxFlow("depot", "harbour", road => road.Km);

GraphView.Save(graph, "roads-checked.html", new GraphViewOptions<string, Road>
{
    Title = "Delivery network",
    EdgeWeight = road => road.Km,
    Overlays =
    [
        GraphOverlay.FromPath("route", route, road => road.Km),
        GraphOverlay.FromMaxFlow("bottleneck", flow),
        GraphOverlay.FromVerification("flow check", flow.Verify(graph, road => road.Km)),
    ],
});

Console.WriteLine($"route cost {route.Cost}, max flow {flow.MaxFlow}");
// expected output
// route cost 8, max flow 5

record Road(string Source, string Target, int Km) : IEdge<string>;
```

The route overlay labels every vertex with the distance so far, the bottleneck overlay draws the cut edges `depot -> north` and `east -> north` between the two sides, `depot` and `east` against the rest, and the check overlay shows "verified: optimal". Edge classes are matched by reference, so parallel edges stay apart; edge structs, such as `Edge<T>`, are matched by value, so an overlay marks every equal edge. A path or cycle given only as vertices marks the edges between consecutive vertices. A name used twice, or a vertex or edge that the graph doesn't contain, makes `GraphView` and `GraphViewServer` throw an `ArgumentException`.

## From code

The same page is available from the `Net.Code.Graph.Visualization` package, for applications that want to show their own graphs:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Visualization;

var graph = Graph.CreateDirected<string, Road>(
[
    new("depot", "north", 4),
    new("depot", "east", 2),
    new("east", "north", 1),
    new("north", "harbour", 5),
]);

GraphView.Save(graph, "roads.html", new GraphViewOptions<string, Road>
{
    Title = "Delivery network",
    EdgeWeight = road => road.Km,
});

record Road(string Source, string Target, int Km) : IEdge<string>;
```

`GraphView.ToHtml` returns the page as a string instead. `GraphViewServer` serves the page with routes on demand, like `graph view --live`, until it is disposed:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Visualization;

var graph = Graph.CreateUndirected<string>([("depot", "north"), ("north", "harbour"), ("depot", "east")]);

await using var server = GraphViewServer.Start(graph);
Console.WriteLine($"Open {server.Url} and press Enter to stop.");
Console.ReadLine();
```

The server copies the graph when it starts, so later changes to the graph are not shown.

## How it works and its limits

Every analysis runs in C# with Net.Code.Graph when the page is generated, and the results are embedded in the page as data; the browser only lays out, draws and animates. Vertex labels and titles are escaped, so any text in the input is safe to embed.

A written page needs a shortest-path tree for every possible starting vertex, which takes space proportional to the square of the vertex count. It therefore precomputes routes only for graphs of up to 400 vertices (`GraphViewOptions.RouteVertexLimit`); above that, clicking a vertex inspects it and every other view still works. [Live mode](#live-mode) has no such limit: on the 100,000-vertex test graph below, one click costs the server about a third of a second. On a directed graph with a negative weight each click runs Bellman-Ford, whose cost grows with vertices times edges, so large graphs of that kind answer much more slowly. Negative weights are supported on directed graphs through Bellman-Ford. A written page turns routes off when the graph has a negative cycle; a live page refuses routes only from vertices that can reach one. In both cases the inspector says why.

From 2,500 vertices plus edges on (`GraphViewOptions.WebGLThreshold`), the page draws edges and vertices with the graphics card through WebGL 2, and labels, arrows and highlights with the 2D canvas above them; a browser without WebGL 2 falls back to the 2D canvas for everything. From 3,000 vertices on, the force layout runs in a background worker, so the page can be panned, zoomed and clicked while the layout is still settling. `--renderer canvas` or `--renderer webgl` overrides the choice.

The table gives frames per second in Microsoft Edge in a 1600 × 900 window on a laptop with integrated Intel Arc 140V graphics, for random connected graphs with about 1.5 edges per vertex, measured while the layout settles and while dragging the view. "Before" is the page as it was before the WebGL renderer and the layout worker; "canvas" and "WebGL" are the current page forced to each renderer. Below 2,500 vertices plus edges, the 2D canvas kept 50 frames per second or more while settling (500 and 1,000 vertices) and starts a little faster, which is why `auto` switches there.

| Vertices | Edges | Before, settling / panning | Canvas, settling / panning | WebGL, settling / panning | Layout settles after |
|---:|---:|---|---|---|---|
| 2,000 | 3,000 | 21 / 51 | 20 / 60 | 60 / 60 | 5 seconds |
| 20,000 | 30,000 | 0.6 / 3.6 | 1.4 / 5 | 60 / 60 | 15 to 21 seconds |
| 100,000 | 150,000 | 0.1 / 0.9 | not measured | about 40 / 60 | about 2 minutes |

At 100,000 vertices the frame rate stays high, but the layout worker delivers new positions only about twice a second while it settles, so the drawing moves in steps until it comes to rest.
Generating the 100,000-vertex page takes about two seconds and produces a 6.6 MB file. Graphs with self-loops have no proper coloring, so the Coloring view is turned off for them.
## Linking to a view and scripting it

A page opens in a given state when its address carries a hash such as `roads.html#view=weak&from=Depot&to=Harbour`: `view` names one of the views listed above, and `from` and `to` are vertex labels (URL-encoded) that select a vertex and show the route to another. As the user clicks, the hash follows, so the address can be copied and shared. Values that do not apply to the graph are ignored. The view keys are `structure`, `components`, `cycles`, `influence`, `weak`, `layers`, `tree`, `coloring` and `communities`, and `overlay:<name>` for each overlay, such as `#view=overlay:shortest-path`. A page with overlays opens on the first one, so its address always names the view, also `view=structure`.

A page that embeds the view, for example in an `iframe`, can drive it through `window.graphView`. Every call checks its input and returns whether it changed anything, so a call that does not apply is harmless:

| Member | Effect |
|---|---|
| `lens(key)` | Switches to a view; `false` when the key is unknown or the view does not apply to this graph. |
| `lenses()` | Lists every view as `{ key, name, available, why }`, where `why` explains an unavailable view. |
| `indexOf(label)` | Returns a vertex's index in `data.labels`, or `-1`. |
| `select(index)` | Selects a vertex and starts its wave; `-1` clears the selection. |
| `route(index)` | Shows the route from the selected vertex; `false` without a selection, on a written page above the route limit, or for the selected vertex itself. On a live page the route appears once the server has answered. |
| `settled()` | Whether the layout has come to rest. |
| `screenOf(index)` | The vertex's position in page pixels, or `null`. |
| `data` | The embedded graph data. |
| `renderer` | `"webgl"` or `"canvas"`: what draws the page right now. |
| `live` | Whether a server computes routes on demand (`graph view --live`). |

Indexes are stable within one generated file but can change when the file is generated again, so links and stored state should use labels. When the page is inside a frame, every change of view, selection or route is also posted to the parent window as `{ type: "graphView", view, from, to }`, with labels or `null`. Inside an `about:srcdoc` frame the page does not try to update its own address.

