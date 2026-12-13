# Layout with MSAGL

The `Net.Code.Graph.Msagl` package lays out a graph with Microsoft Automatic Graph Layout (MSAGL), Microsoft's open-source graph layout library, and gives the result back as plain Net.Code.Graph values: where each vertex sits, how each edge runs, and how large the drawing is. Use it when an application draws a graph itself, in a desktop or web user interface, in a report or in a generated image, and needs the coordinates. The package can also write the layout as a Scalable Vector Graphics (SVG) file, so a picture of a graph needs no external tool.

```bash
dotnet add package Net.Code.Graph.Msagl --prerelease
```

The package depends on Net.Code.Graph and on [Msagl](https://www.nuget.org/packages/Msagl), the core MSAGL package that the [automatic-graph-layout](https://github.com/microsoft/automatic-graph-layout) repository links to, licensed under MIT. That package asks for license acceptance, so Visual Studio may show its MIT license when you add `Net.Code.Graph.Msagl`.

## A first layout

`ComputeLayout` is an extension method on directed and undirected graphs. Without options it draws a layered layout from top to bottom, with every vertex in a box wide enough for its label:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Msagl;

var build = Graph.CreateDirected<string>(
[
    ("restore", "compile"),
    ("compile", "test"),
    ("compile", "pack"),
    ("test", "publish"),
    ("pack", "publish"),
]);

var layout = build.ComputeLayout();

var restore = layout.GetVertex("restore");
var publish = layout.GetVertex("publish");
Console.WriteLine(layout.Vertices.Count); // 5
Console.WriteLine(restore.Center.Y < publish.Center.Y); // True
Console.WriteLine(layout.Edges[0].Route.Count > 0); // True

string svg = layout.ToSvg(); // File.WriteAllText("build.svg", svg) saves the picture
Console.WriteLine(svg.StartsWith("<svg", StringComparison.Ordinal)); // True
```

The result is a `GraphLayout<TVertex, TEdge>`. Its coordinates follow the convention of SVG and most drawing libraries: x grows to the right, y grows down, and the whole drawing fits the rectangle from (0, 0) to `layout.Size`. MSAGL itself measures y upwards; the package turns the drawing over, so that the top of the layout is the top of the screen. One unit is one pixel when the drawing is shown at its natural size.

`layout.Vertices` lists one `VertexLayout<TVertex>` per vertex, in the order of the graph, with the vertex, its label, the `Center` of its box and its `Size`. `GetVertex` and `TryGetVertex` find the placement of a given vertex, using the graph's vertex comparer. `layout.Edges` lists one `EdgeLayout<TVertex, TEdge>` per edge, also in graph order. Parallel edges each have their own entry and their own route, even when the edges are equal values, so match edges to routes by position rather than by looking up an edge.

A route runs from the boundary of the source box to the boundary of the target box, as a list of connected cubic Bézier pieces: each `BezierSegment` has a start point, two control points and an end point, and starts where the previous one ends. Straight parts come back as pieces with their control points on the line, so one drawing call, such as `bezierCurveTo` in a browser canvas or `C` in an SVG path, draws any route. `Start` and `End` give the two ends; draw an arrowhead at `End` for a directed graph. `ToSvg` does exactly that: it draws every box with its label and every route, with arrowheads only when the graph is directed.

## Options

`MsaglLayoutOptions<TVertex>` chooses the algorithm and how vertices look. Every property has a default, so set only what you need:

| Property | Default | Meaning |
|---|---|---|
| `Algorithm` | `Layered` | `Layered` (Sugiyama layers, for directed graphs and hierarchies), `MultidimensionalScaling` (distances follow the number of edges between vertices, for networks without a direction) or `ForceDirected` (MSAGL's fast incremental layout). |
| `Direction` | `TopToBottom` | Where the edges of a layered layout point: `TopToBottom`, `LeftToRight`, `BottomToTop` or `RightToLeft`. Other algorithms ignore it. |
| `EdgeRouting` | `Automatic` | `Automatic` (splines along the layers in a layered layout, straight lines otherwise), `StraightLines`, `Splines` or `Rectilinear` (horizontal and vertical lines with rounded corners). |
| `VertexLabel` | the vertex's string form | The text of a vertex. |
| `VertexSize` | from the label | The width and height of a vertex box. The default is 28 units high and about 7 units wide per character. |
| `Seed` | none | The seed of the randomized vertex ordering of a layered layout. |

The next example lays out an undirected network with multidimensional scaling (MDS), gives every vertex a square box and draws straight edges:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Msagl;

var network = Graph.CreateUndirected<string>(
[
    ("router", "switch-a"),
    ("router", "switch-b"),
    ("switch-a", "server-1"),
    ("switch-a", "server-2"),
    ("switch-b", "server-3"),
]);

var layout = network.ComputeLayout(new MsaglLayoutOptions<string>
{
    Algorithm = MsaglLayoutAlgorithm.MultidimensionalScaling,
    EdgeRouting = MsaglEdgeRouting.StraightLines,
    VertexLabel = name => name.ToUpperInvariant(),
    VertexSize = _ => new LayoutSize(80, 80),
});

Console.WriteLine(layout.IsDirected); // False
Console.WriteLine(layout.GetVertex("router").Label); // ROUTER
Console.WriteLine(layout.GetVertex("router").Size); // LayoutSize { Width = 80, Height = 80 }
```

## Same input, same layout

The same graph with the same options gives the same layout every time, with one exception: MSAGL's general spline router, chosen with `EdgeRouting = MsaglEdgeRouting.Splines`, can route an edge a little differently from one run to the next. The vertex positions stay the same, and the other routings, `Automatic` included, are repeatable. The layered layout orders the vertices of each layer with a seeded random search; another `Seed` can find an ordering with fewer crossings, and the same seed always gives the same ordering. MSAGL computes in floating point, so the coordinates on a different processor or .NET runtime can differ in the last digits.

A layout of a large graph can take seconds. `ComputeLayout` takes a `CancellationToken` as its last argument; when the token is cancelled, MSAGL stops at its next check and `ComputeLayout` throws `OperationCanceledException`.

## Working with MSAGL directly

MSAGL has many more settings than the options above, such as constraints that keep vertices in the same layer, packing of disconnected parts and edge bundling. To use them, build the MSAGL `GeometryGraph` with `ToGeometryGraph`, run any MSAGL algorithm on it, and read the result back with `MsaglLayout.ReadLayout`. Every MSAGL node carries its vertex as `UserData`, and every MSAGL edge its graph edge. `CreateLayoutSettings` turns the options into MSAGL settings to start from:

```csharp
using Microsoft.Msagl.Layout.Layered;
using Microsoft.Msagl.Miscellaneous;
using Net.Code.Graph;
using Net.Code.Graph.Msagl;

var graph = Graph.CreateDirected<string>([("a", "b"), ("a", "c"), ("b", "d"), ("c", "d")]);
var options = new MsaglLayoutOptions<string>();

var geometry = graph.ToGeometryGraph(options);
var settings = (SugiyamaLayoutSettings)options.CreateLayoutSettings();
settings.LayerSeparation = 80;
var b = geometry.Nodes.Single(node => (string)node.UserData == "b");
var c = geometry.Nodes.Single(node => (string)node.UserData == "c");
settings.AddSameLayerNeighbors(c, b);
LayoutHelpers.CalculateLayout(geometry, settings, null);

var layout = MsaglLayout.ReadLayout<string, Edge<string>>(geometry, isDirected: true);
Console.WriteLine(layout.GetVertex("c").Center.X < layout.GetVertex("b").Center.X); // True
```

`ReadLayout` needs the graph's vertex and edge types, whether to draw arrowheads, and optionally the vertex labels and comparer. It turns the drawing over and moves it to (0, 0) in the same way as `ComputeLayout`.

## From the command line

The [graph tool](GRAPH_CLI.md) uses this package to draw SVG without Graphviz:

```bash
graph render --input route-map.dot --format svg --layout msagl
```

It writes `route-map.svg` next to the input, with a layered layout and the labels chosen with `--vertex-label-key`.
