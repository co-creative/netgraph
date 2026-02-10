# Modeling Graphs in .NET

`Net.Code.Graph` supports both value and reference types for vertices and edges.

Use this chapter to choose a stable model before algorithm work.

## Option A: Class-Based Domain Model

Use classes when you want richer object behavior and identity/lifecycle semantics.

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

var graph = Graph.CreateDirected<Airport, FlightEdge>(
[
    new(new Airport("BRU"), new Airport("AMS"), 157),
    new(new Airport("AMS"), new Airport("CPH"), 620),
    new(new Airport("BRU"), new Airport("CDG"), 264)
]);
```

## Option B: Record Struct Model

Use record structs for compact immutable value models.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Abstractions;

readonly record struct City(string Id);

readonly record struct Road(City Source, City Target, double Minutes) : IEdge<City>;

var graph = Graph.CreateDirected<City, Road>(
[
    new(new City("A"), new City("B"), 5),
    new(new City("B"), new City("C"), 7),
    new(new City("A"), new City("C"), 20)
]);
```

## Modeling Heuristics

1. Keep `TVertex` immutable whenever possible.
2. Put algorithm-specific data on edges (for example `Weight`, `Capacity`).
3. If using class vertices, ensure equality behavior matches your domain.

## CLI Tie-In

Your CLI inputs are text-based models of the same concepts.

1. Vertex identity in DOT/GML/GraphML maps to `TVertex`.
2. Edge attributes such as `weight` map to edge metadata used by algorithms.

Try this:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/route-map.dot --json
```

Previous: [Core Concepts](01-core-concepts.md)  
Next: [Traversal and Reachability](03-traversal-and-reachability.md)
