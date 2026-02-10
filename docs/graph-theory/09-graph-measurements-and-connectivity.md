# Graph Measurements and Connectivity

Common graph measurements:

Degree (undirected) is the number of incident edges, while in-degree and out-degree are the incoming and outgoing counts in directed graphs. Distance is shortest-path cost between vertices. Eccentricity is the maximum distance from one vertex to any reachable vertex, radius is the minimum eccentricity, and diameter is the maximum eccentricity.

Connectivity concepts:

Weakly connected components ignore direction, while strongly connected components respect direction and require mutual reachability.

## Measurement Theory

Eccentricity of vertex `v` is the farthest distance from `v` to any reachable vertex. Radius is the minimum eccentricity across vertices, diameter is the maximum eccentricity, and centers are vertices whose eccentricity equals the radius. Radius gives a best-case bound on worst-case travel, diameter captures global spread, and centers are useful hub candidates under distance-based criteria.

## Example: Degrees and Distances in Code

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

var measurements = graph.Algorithms().Measurements();

var inDegree = measurements.InDegrees();
var outDegree = measurements.OutDegrees();
var eccentricityOfA = measurements.Eccentricity("A", edge => edge.Weight);

var distanceMetrics = measurements.DistanceMetrics(edge => edge.Weight);
var radius = distanceMetrics.Radius;
var diameter = distanceMetrics.Diameter;
var centers = distanceMetrics.Centers;
```

`DistanceMetrics` ignores unreachable vertices when evaluating each source eccentricity.

## Connectivity Theory

Weak connectivity asks whether the graph is connected when direction is ignored. Strong connectivity asks whether every vertex can reach every other vertex following direction. Strong components partition directed graphs into maximal mutually reachable groups.

## Example: Weak and Strong Components

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Structures;

var graph = Graph.FromEdges(
    new Edge<string>("A", "B"),
    new Edge<string>("B", "A"),
    new Edge<string>("B", "C"),
    new Edge<string>("D", "E"));

var weak = graph.Algorithms().Structure().WeaklyConnectedComponents();
var strong = graph.Algorithms().Structure().StronglyConnectedComponents();

// weak.ComponentCount and strong.ComponentCount can differ significantly.
```

## CLI Illustration

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/route-map.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run shortest-path --input docs/graph-theory/dot/route-map.dot --source B --target F --algorithm dijkstra --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run components --input docs/graph-theory/dot/walks-and-cycles.dot --kind strong --json
```

`inspect` is useful for quick shape checks. Distance-oriented measurements can then be computed in code with algorithm APIs, while component structure can be queried from CLI.

## Practice

1. Add an isolated vertex to `route-map.dot`.
2. Re-run `inspect`.
3. Decide whether to include isolated vertices in your metric reporting policy.

Previous: [Walks, Paths, and Cycles](08-walks-paths-and-cycles.md)  
Next: [Cut Vertices, Bridges, and Matching](10-cut-vertices-bridges-and-matchings.md)
