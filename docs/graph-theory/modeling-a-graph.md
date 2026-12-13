# Modeling a Graph

Why does the route report change after a data import, when the airports and flights look exactly the same as before? Most often the graph did not change at all: the identity of its vertices did. `BRU` from one system and `bru` from another became two airports, and every route through one of them silently lost half its flights.

## The idea

Modeling is where most graph bugs are created or avoided. A graph algorithm only ever asks two questions about your data: is this the same vertex as that one, and which edges leave it? The first question is answered by equality, the second by the edges you add. Get equality wrong and the algorithm works perfectly on a graph you did not mean to build.

Choose a vertex type whose equality matches what "the same thing" means in your domain. Strings and numbers work for identifiers. Records and record structs compare by value, so two `Airport("BRU")` instances are the same vertex; a plain class compares by reference, so two instances with equal fields are different vertices unless the class overrides equality. When identifiers arrive in mixed forms, give the graph a comparer instead of cleaning every value by hand.

Edges carry the relation and any data that comes with it: a distance, a capacity, a cost, a kind. With only names, an edge is a `(source, target)` pair. For anything more, declare an edge type that implements `IEdge<TVertex>`; a positional record or record struct is the shortest way to do that, and both are first-class. Record structs avoid an allocation per edge, which matters for graphs with millions of edges; classes suit edges that are rich domain objects with behaviour of their own.

```dot live from=BRU height=320
digraph Flights {
  graph [label="Flights and their distance in kilometres"];

  BRU -> AMS [weight=157];
  BRU -> CDG [weight=264];
  AMS -> CPH [weight=620];
  CDG -> CPH [weight=1027];
  AMS -> CDG [weight=398];
}
```

## Model it

A record struct edge with a distance, between record vertices:

```csharp
using Net.Code.Graph;

var flights = Graph.CreateDirected<Airport, Flight>(
[
    new(new("BRU"), new("AMS"), 157),
    new(new("BRU"), new("CDG"), 264),
    new(new("AMS"), new("CPH"), 620),
    new(new("CDG"), new("CPH"), 1027),
    new(new("AMS"), new("CDG"), 398),
]);

var route = flights.ShortestPath(new("BRU"), new("CPH"), flight => flight.Km);
Console.WriteLine(route); // Airport { Code = BRU } -> Airport { Code = AMS } -> Airport { Code = CPH } (cost 777)

record Airport(string Code);
readonly record struct Flight(Airport Source, Airport Target, int Km) : IEdge<Airport>;
```

The same graph with string vertices and a comparer that ignores case, so data from systems that disagree on casing still lands on one vertex per airport:

```csharp
using Net.Code.Graph;

var flights = Graph.CreateDirected<string, Flight>(
[
    new("BRU", "AMS", 157),
    new("bru", "CDG", 264),
    new("AMS", "CPH", 620),
    new("cdg", "CPH", 1027),
],
StringComparer.OrdinalIgnoreCase);

Console.WriteLine(flights.VertexCount); // 4
Console.WriteLine(flights.OutDegree("BRU")); // 2

readonly record struct Flight(string Source, string Target, int Km) : IEdge<string>;
```

Without the comparer, the graph would have six vertices, and `BRU` would have one outgoing flight instead of two.

## Answer the question

When a report changes after an import, check the shape of the graph before you suspect the algorithm. The vertex and edge counts tell you whether identity held: more vertices than real-world things means equality is splitting them. Count them in code, as above, or from the exported file, here [flights.dot](dot/flights.dot):

```bash
graph inspect --input flights.dot
# vertices: 4
# edges: 5
```

Then run one small query whose answer you know, such as the shortest route between two airports, and compare it with what you expect:

```bash
graph run shortest-path --input flights.dot --source BRU --target CPH
# distance: 777
# path: BRU -> AMS -> CPH
```

If identity and the known answer both hold, the model is a good baseline for everything that follows.

## Try it

Open the flight graph above in the playground with its button, and change the `AMS` of `AMS -> CPH` into `ams`. The status line now counts five vertices, and the shortest path from `BRU` to `CPH` goes through `CDG` at a cost of 1291 instead of 777. The DOT reader compares names exactly, as the library does without a comparer.
