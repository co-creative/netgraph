# Graph Measurements and Connectivity

Where should a response hub be placed in a transport network, and which regions become isolated if key links fail?

## Concept

Graph measurements quantify structure so decisions are not based on visual guesswork. Degree counts local connections. Distance measures route cost. Eccentricity captures the farthest reachable point from one vertex, radius is the minimum eccentricity across all vertices, diameter is the maximum, and centers are vertices achieving the radius.

Connectivity adds resilience context. Weakly connected components ignore direction, while strongly connected components require mutual reachability under direction. In directed systems, the difference between weak and strong connectivity can be substantial and operationally important.

## Model It with `Net.Code.Graph`

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct WeightedEdge(string Source, string Target, double Weight) : IEdge<string>;

var graph = Graph.CreateDirected<string, WeightedEdge>(
[
    new("A", "B", 2),
    new("A", "C", 6),
    new("B", "C", 2),
    new("B", "D", 2),
    new("C", "D", 2),
    new("D", "E", 1),
    new("E", "F", 1)
]);
```

## Solve the Question

Compute metric candidates for hub and spread analysis:

```csharp
var measurements = graph.Algorithms().Measurements();

var inDegree = measurements.InDegrees();
var outDegree = measurements.OutDegrees();
var eccentricityOfA = measurements.Eccentricity("A", edge => edge.Weight);
var distanceMetrics = measurements.DistanceMetrics(edge => edge.Weight);

var radius = distanceMetrics.Radius;
var diameter = distanceMetrics.Diameter;
var centers = distanceMetrics.Centers;
```

Compute component structure for isolation analysis:

```csharp
var connectivityGraph = Graph.CreateDirected<string>(
[
    new("A", "B"),
    new("B", "A"),
    new("B", "C"),
    new("D", "E")
]);

var weak = connectivityGraph.Algorithms().Structure().WeaklyConnectedComponents();
var strong = connectivityGraph.Algorithms().Structure().StronglyConnectedComponents();
```

For explicit failure-tolerance baselines, evaluate edge and vertex connectivity on an undirected projection:

```csharp
var resilienceGraph = Graph.CreateUndirected<string>(
[
    new("A", "B"),
    new("B", "C"),
    new("C", "D"),
    new("B", "D")
]);

var resilience = resilienceGraph.Algorithms().Resilience().Connectivity();
var edgeConnectivity = resilience.EdgeConnectivity;
var vertexConnectivity = resilience.VertexConnectivity;
```

CLI checks:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/route-map.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source B --target F --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run components --input docs/graph-theory/dot/walks-and-cycles.dot --kind strong --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run resilience --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
```

## Practice

1. Add an isolated vertex to `route-map.dot`.
2. Re-run `inspect` and component analysis.
3. Decide how isolated vertices should affect your metric-reporting policy.

Previous: [Walks, Paths, and Cycles](08-walks-paths-and-cycles.md)  
Next: [Cut Vertices, Bridges, and Matching](10-cut-vertices-bridges-and-matchings.md)

