# Modeling Graphs in .NET

## Real-Life Question

How should a team model airports, roads, or services so graph algorithms stay correct when data grows and objects are reused across the application?

## Concept

Modeling is where many graph bugs are created or avoided. The most common failures come from unstable identity, accidental mutability, or equality semantics that do not match domain intent. `Net.Code.Graph` supports both value and reference models, so the important choice is not "which one is modern," but "which one keeps identity and algorithm behavior predictable in this domain."

Class models are useful when vertices or edges are rich domain objects with lifecycle and behavior. Record struct models are useful when vertices or edges are compact immutable values and you want low-friction equality semantics. Both are first-class in this library.

## Model It with `Net.Code.Graph`

Class-based model:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

sealed record class Airport(string Code);

sealed class FlightEdge(Airport source, Airport target, double distanceKm) : IEdge<Airport>
{
    public Airport Source { get; } = source;
    public Airport Target { get; } = target;
    public double DistanceKm { get; } = distanceKm;
}

var flightGraph = Graph.CreateDirected<Airport, FlightEdge>(
[
    new(new Airport("BRU"), new Airport("AMS"), 157),
    new(new Airport("AMS"), new Airport("CPH"), 620),
    new(new Airport("BRU"), new Airport("CDG"), 264)
]);
```

Record-struct model:

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct City(string Id);
readonly record struct Road(City Source, City Target, double Minutes) : IEdge<City>;

var roadGraph = Graph.CreateDirected<City, Road>(
[
    new(new City("A"), new City("B"), 5),
    new(new City("B"), new City("C"), 7),
    new(new City("A"), new City("C"), 20)
]);
```

## Solve the Question

For each model, run a small path query and verify behavior before committing to a wider design.

```csharp
var result = roadGraph.Algorithms().ShortestPath().Dijkstra(new City("A"), edge => edge.Minutes);
var canReach = result.TryGetPath(new City("C"), out var path);
```

Then validate your serialized input shape with CLI:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/route-map.dot --json
```

If identity semantics and algorithm output both look stable, your model is a good baseline.

Previous: [Core Concepts](01-core-concepts.md)  
Next: [Traversal and Reachability](03-traversal-and-reachability.md)
