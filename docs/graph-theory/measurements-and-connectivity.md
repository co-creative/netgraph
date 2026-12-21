# Measurements and connectivity

Which city of the rail network below is the best place for a response hub, if the longest trip from the hub to any other city must be as short as possible? The answer is a measurement of the graph, its center. Other measurements say how well the network holds together, for example how many links can fail before a city is cut off.

## Distance, eccentricity and connectivity

The simplest measurement is the degree of a vertex: how many edges touch it. A high degree marks a busy junction, but it says nothing about how far away everything else is. For that, measure distance: the cost of the shortest path between two vertices, as in [Shortest paths](shortest-paths.md).

The eccentricity of a vertex is its distance to the vertex farthest from it: the worst case for a hub placed there. The radius of a graph is the smallest eccentricity of any vertex, and the vertices that achieve it are the centers of the graph; they are the best places for a hub when what matters is the worst trip. The diameter is the largest eccentricity: the longest shortest trip anywhere in the network. Every one of these needs the graph to be connected, because an unreachable vertex is infinitely far away.

Connectivity asks whether, and how well, the graph holds together. An undirected graph is connected when there is a path between every two vertices; otherwise it falls apart into connected components. Directed graphs have two notions. Weakly connected components ignore the arrows, while strongly connected components (from [Walks, paths and cycles](walks-paths-and-cycles.md)) require a path in both directions. For resilience, the edge connectivity of a graph is the smallest number of edges whose removal disconnects it, and the vertex connectivity is the smallest number of vertices. A network with edge connectivity 1 has a single link whose failure splits it.

Click a city in the network below to see how far the others are: they are highlighted in order of travel time. The Influence view, key `4`, sizes cities by how central they are to the flow through the network.

```dot live from=Frankfurt height=460
graph CityRoutes {
  graph [label="Approximate train times between European cities, in hours"];

  Amsterdam -- Brussels [weight=2];
  Amsterdam -- Cologne [weight=3];
  Amsterdam -- Hamburg [weight=5];
  Brussels -- Paris [weight=1.5];
  Brussels -- Cologne [weight=2];
  Brussels -- London [weight=2];
  London -- Paris [weight=2.5];
  Paris -- Lyon [weight=2];
  Paris -- Strasbourg [weight=2];
  Lyon -- Marseille [weight=1.7];
  Lyon -- Geneva [weight=2];
  Strasbourg -- Frankfurt [weight=2];
  Strasbourg -- Zurich [weight=2.3];
  Cologne -- Frankfurt [weight=1];
  Frankfurt -- Munich [weight=3.3];
  Frankfurt -- Berlin [weight=4];
  Hamburg -- Berlin [weight=1.8];
  Hamburg -- Copenhagen [weight=4.7];
  Berlin -- Prague [weight=4.2];
  Munich -- Vienna [weight=4];
  Munich -- Zurich [weight=3.5];
  Prague -- Vienna [weight=4];
  Zurich -- Geneva [weight=2.7];
  Zurich -- Milan [weight=3.3];
  Geneva -- Milan [weight=4];
  Marseille -- Milan [weight=6.5];
}
```

## The rail network

The rail network is undirected, because trains run both ways, and weighted by travel time:

```csharp
using Net.Code.Graph;

var rail = Graph.CreateUndirected<string, Link>(
[
    new("Amsterdam", "Brussels", 2), new("Amsterdam", "Cologne", 3), new("Amsterdam", "Hamburg", 5),
    new("Brussels", "Paris", 1.5), new("Brussels", "Cologne", 2), new("Brussels", "London", 2),
    new("London", "Paris", 2.5), new("Paris", "Lyon", 2), new("Paris", "Strasbourg", 2),
    new("Lyon", "Marseille", 1.7), new("Lyon", "Geneva", 2), new("Strasbourg", "Frankfurt", 2),
    new("Strasbourg", "Zurich", 2.3), new("Cologne", "Frankfurt", 1), new("Frankfurt", "Munich", 3.3),
    new("Frankfurt", "Berlin", 4), new("Hamburg", "Berlin", 1.8), new("Hamburg", "Copenhagen", 4.7),
    new("Berlin", "Prague", 4.2), new("Munich", "Vienna", 4), new("Munich", "Zurich", 3.5),
    new("Prague", "Vienna", 4), new("Zurich", "Geneva", 2.7), new("Zurich", "Milan", 3.3),
    new("Geneva", "Milan", 4), new("Marseille", "Milan", 6.5),
]);

var degrees = rail.Degrees();
var most = degrees.Values.Max();
Console.WriteLine($"{most} connections: {string.Join(", ", degrees.Where(pair => pair.Value == most).Select(pair => pair.Key))}"); // 4 connections: Brussels, Paris, Frankfurt, Zurich

record Link(string Source, string Target, double Hours) : IEdge<string>;
```

## Placing the hub

Place the hub at a center: the city whose farthest destination is closest. Then check how many links can fail before the network splits:

```csharp tab="C#"
using Net.Code.Graph;

var rail = Graph.CreateUndirected<string, Link>(
[
    new("Amsterdam", "Brussels", 2), new("Amsterdam", "Cologne", 3), new("Amsterdam", "Hamburg", 5),
    new("Brussels", "Paris", 1.5), new("Brussels", "Cologne", 2), new("Brussels", "London", 2),
    new("London", "Paris", 2.5), new("Paris", "Lyon", 2), new("Paris", "Strasbourg", 2),
    new("Lyon", "Marseille", 1.7), new("Lyon", "Geneva", 2), new("Strasbourg", "Frankfurt", 2),
    new("Strasbourg", "Zurich", 2.3), new("Cologne", "Frankfurt", 1), new("Frankfurt", "Munich", 3.3),
    new("Frankfurt", "Berlin", 4), new("Hamburg", "Berlin", 1.8), new("Hamburg", "Copenhagen", 4.7),
    new("Berlin", "Prague", 4.2), new("Munich", "Vienna", 4), new("Munich", "Zurich", 3.5),
    new("Prague", "Vienna", 4), new("Zurich", "Geneva", 2.7), new("Zurich", "Milan", 3.3),
    new("Geneva", "Milan", 4), new("Marseille", "Milan", 6.5),
]);

var metrics = rail.DistanceMetrics(link => link.Hours);
Console.WriteLine($"Hub: {string.Join(", ", metrics.Centers)}, at most {metrics.Radius:0.0} hours from any city"); // Hub: Frankfurt, at most 10.5 hours from any city
Console.WriteLine($"Longest trip: {metrics.Diameter:0.0} hours"); // Longest trip: 18.1 hours

var resilience = rail.ConnectivityResilience();
Console.WriteLine($"Links that must fail to split the network: {resilience.EdgeConnectivity}"); // Links that must fail to split the network: 1

record Link(string Source, string Target, double Hours) : IEdge<string>;
```

```bash tab="Command line"
graph inspect --input city-routes.dot
graph run centrality --input city-routes.dot
graph run resilience --input city-routes.dot --json
```

A hub in Frankfurt reaches every city within 10.5 hours; the farthest is Copenhagen. The longest shortest trip in the network, Milan to Copenhagen, takes 18.1 hours. An edge connectivity of 1 means that a single link keeps part of the network attached: Copenhagen's only connection is the one to Hamburg. That is a bridge, the subject of the next chapter, [Weak points and matchings](weak-points-and-matchings.md).

In a directed graph, weak and strong components can disagree. In a road network with one-way streets, a district can be weakly connected to the rest, so it appears on the map as attached, yet impossible to leave:

```csharp
using Net.Code.Graph;

var streets = Graph.CreateDirected<string>([("A", "B"), ("B", "A"), ("B", "C"), ("D", "E")]);

Console.WriteLine(streets.WeaklyConnectedComponents().ComponentCount); // 2
Console.WriteLine(streets.StronglyConnectedComponents().ComponentCount); // 4
```

The command line commands run on [city-routes.dot](dot/city-routes.dot); `centrality` reports closeness and betweenness for every city, two more ways of saying how central a vertex is.

## Try it

Open the [city network in the playground](https://co-creative.github.io/netgraph/playground/?sample=city-routes&ask=weak) with the weak points question, and add a second connection for Copenhagen, such as `Copenhagen -- Berlin [weight=7];`. The bridge to Copenhagen disappears from the answer. Then add an isolated city, `Oslo;`, and ask for the [connected components](https://co-creative.github.io/netgraph/playground/?sample=city-routes&ask=components): the network now has two, and a hub anywhere is infinitely far from Oslo, so distance measurements only make sense per component.
