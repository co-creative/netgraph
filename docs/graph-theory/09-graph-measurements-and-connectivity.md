# Graph Measurements and Connectivity

Common graph measurements:

1. Degree (undirected): number of incident edges.
2. In-degree / out-degree (directed): incoming and outgoing edges.
3. Distance: shortest path cost between two vertices.
4. Eccentricity: max distance from one vertex to any reachable vertex.
5. Radius: minimum eccentricity.
6. Diameter: maximum eccentricity.

Connectivity concepts:

1. Weakly connected components (ignoring direction).
2. Strongly connected components (respecting direction).

## Measurement Theory

1. Eccentricity of vertex `v`: farthest distance from `v` to any reachable vertex.
2. Radius: minimum eccentricity across vertices.
3. Diameter: maximum eccentricity across vertices.
4. Center: vertices whose eccentricity equals the radius.

Interpretation:

1. Radius indicates best-case worst-case distance.
2. Diameter indicates global spread of the graph.
3. Centers are natural hub candidates under distance-based criteria.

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

1. Weak connectivity asks: "Is the graph connected if we ignore edge direction?"
2. Strong connectivity asks: "Can every vertex reach every other vertex following directions?"
3. Strong components partition directed graphs into maximal mutually reachable groups.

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
