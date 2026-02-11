# Modeling Graphs in .NET

`Net.Code.Graph` supports both value and reference types for vertices and edges.

Use this chapter to choose a stable model before algorithm work. Modeling choices have direct impact on correctness, performance, and usability. In graph systems, the hardest bugs often come from identity mismatches: two vertices that look the same to humans but are not equal for the runtime, or mutable vertex fields that change after insertion. A deliberate model up front prevents these classes of problems.

## Option A: Class-Based Domain Model

Use classes when you want richer object behavior and identity/lifecycle semantics. This is usually the right choice when vertices are long-lived domain objects with metadata and behavior beyond graph algorithms, or when you need to integrate with existing object graphs in application code. In that case, treat equality semantics as an explicit design decision, not an accidental default.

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

Use record structs for compact immutable value models. This style works well when vertices and edges are lightweight value carriers and you want predictable copy/equality behavior with minimal ceremony. For many algorithm-focused workloads, immutable value types reduce incidental complexity and make fixtures easier to reason about.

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

Keep `TVertex` immutable whenever possible, place algorithm-specific data on edges (for example `Weight` or `Capacity`), and make class-vertex equality behavior an explicit domain decision instead of an accidental default.

In practice, start from the simplest stable model that preserves domain meaning. If the graph is primarily computational, value models are often enough. If the graph is tightly coupled to a rich domain model, classes may be more natural. Either way, avoid hidden mutable state on identity-bearing fields once vertices are inside graph structures.

## Command-Line Interface (CLI) Tie-In

Your CLI inputs are text-based models of the same concepts.

Vertex identity in DOT/GML/GraphML maps to `TVertex`, and edge attributes such as `weight` map naturally to edge metadata consumed by algorithms.

Try this:

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- inspect --input docs/graph-theory/dot/route-map.dot --json
```

Previous: [Core Concepts](01-core-concepts.md)  
Next: [Traversal and Reachability](03-traversal-and-reachability.md)
