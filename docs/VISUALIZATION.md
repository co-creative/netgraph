# Interactive graph view

`graph view` turns a graph file into an interactive page and opens it in your browser. Use it to see how a graph is shaped, check what an algorithm returns on your own data, or share a picture of a dependency problem with your team.

```bash
graph view city-routes.dot
```

The command reads GraphML, DOT or GML, writes `city-routes.html` next to the input and opens it. [city-routes.dot](graph-theory/dot/city-routes.dot), the rail network of the course, is a good file to start with. The page is one self-contained file: it needs no network access, no installation and no server, so you can attach it to a ticket or open it on another machine.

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
| `--output <file>` | Where to write the page. Defaults to the input path with an `.html` extension. |
| `--no-open` | Write the page without starting a browser. |
| `--title <text>` | The page title. Defaults to the input file name. |
| `--weight-key <key>` | The edge attribute that holds the weight. Without it, the view uses `weight` when every edge has a numeric `weight`, and counts steps otherwise. |
| `--vertex-label-key <key>` | The vertex attribute to show as its label (GraphML data keys). |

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

`GraphView.ToHtml` returns the page as a string instead.

## How it works and its limits

Every analysis runs in C# with Net.Code.Graph when the page is generated, and the results are embedded in the page as data; the browser only lays out, draws and animates. Vertex labels and titles are escaped, so any text in the input is safe to embed.

Routes need a shortest-path tree for every possible starting vertex, which takes space proportional to the square of the vertex count. The view therefore precomputes routes only for graphs of up to 400 vertices (`GraphViewOptions.RouteVertexLimit`); above that, clicking a vertex inspects it and every other view still works. For one route in a larger graph, use `graph run shortest-path`. Negative weights are supported on directed graphs through Bellman-Ford; when the graph has a negative cycle, routes are turned off and the inspector says why.

The page draws with the browser's 2D canvas, and its speed depends mostly on the number of edges. Measured in Microsoft Edge on a laptop with an integrated Intel Arc GPU, while the layout settles:

| Vertices | Edges | Frames per second |
|---:|---:|---|
| 2,000 | about 3,000 | 40 to 60, settles within seconds |
| 20,000 | about 30,000 | about 8: usable, not smooth |
| 100,000 | – | seconds per frame: not practical |

Page generation is not the bottleneck at any of these sizes. A renderer that uses the graphics card (WebGL) for large graphs is planned, together with a live mode; see [What's next](ROADMAP.md). Graphs with self-loops have no proper coloring, so the Coloring view is turned off for them.

## Linking to a view and scripting it

A page opens in a given state when its address carries a hash such as `roads.html#view=weak&from=Depot&to=Harbour`: `view` names one of the views listed above, and `from` and `to` are vertex labels (URL-encoded) that select a vertex and show the route to another. As the user clicks, the hash follows, so the address can be copied and shared. Values that do not apply to the graph are ignored. The view keys are `structure`, `components`, `cycles`, `influence`, `weak`, `layers`, `tree`, `coloring` and `communities`.

A page that embeds the view, for example in an `iframe`, can drive it through `window.graphView`. Every call checks its input and returns whether it changed anything, so a call that does not apply is harmless:

| Member | Effect |
|---|---|
| `lens(key)` | Switches to a view; `false` when the key is unknown or the view does not apply to this graph. |
| `lenses()` | Lists every view as `{ key, name, available, why }`, where `why` explains an unavailable view. |
| `indexOf(label)` | Returns a vertex's index in `data.labels`, or `-1`. |
| `select(index)` | Selects a vertex and starts its wave; `-1` clears the selection. |
| `route(index)` | Shows the route from the selected vertex; `false` without a selection, above the route limit, or for the selected vertex itself. |
| `settled()` | Whether the layout has come to rest. |
| `screenOf(index)` | The vertex's position in page pixels, or `null`. |
| `data` | The embedded graph data. |

Indexes are stable within one generated file but can change when the file is generated again, so links and stored state should use labels. When the page is inside a frame, every change of view, selection or route is also posted to the parent window as `{ type: "graphView", view, from, to }`, with labels or `null`. Inside an `about:srcdoc` frame the page does not try to update its own address.

