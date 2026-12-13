# Measurements

These methods put numbers on a graph: how many edges touch a vertex (its degree), how far the farthest vertex is (eccentricity, radius and diameter), and how many edges or vertices must fail before an undirected graph falls apart (edge and vertex connectivity).

```csharp
using Net.Code.Graph;

var rail = Graph.CreateUndirected<string, Link>(
[
    new("Brussels", "Paris", 1.5), new("Brussels", "Amsterdam", 2), new("Brussels", "Cologne", 2),
    new("Cologne", "Frankfurt", 1), new("Paris", "Frankfurt", 4), new("Amsterdam", "Cologne", 3),
]);

Console.WriteLine(rail.Degree("Brussels")); // 3

var metrics = rail.DistanceMetrics(link => link.Hours);
Console.WriteLine($"radius {metrics.Radius}, diameter {metrics.Diameter}, center {string.Join(", ", metrics.Centers)}"); // radius 3, diameter 4, center Brussels

var resilience = rail.ConnectivityResilience();
Console.WriteLine($"{resilience.EdgeConnectivity} links, {resilience.VertexConnectivity} cities"); // 2 links, 2 cities

record Link(string Source, string Target, double Hours) : IEdge<string>;
```

## Methods

| Method | Graph | Returns |
|---|---|---|
| `Degree(vertex)`, `Degrees()` | undirected | `int`, or a dictionary from vertex to degree. |
| `InDegree(vertex)`, `OutDegree(vertex)`, `InDegrees()`, `OutDegrees()` | directed | `int`, or a dictionary from vertex to degree. |
| `Eccentricity(source, weight)` | both | `double`: the distance from `source` to the vertex farthest from it. |
| `Radius(weight)`, `Diameter(weight)` | both | `double`: the smallest and the largest eccentricity. |
| `DistanceMetrics(weight)` | both | `DistanceMetricsResult<TVertex>`: `Eccentricities`, `Radius`, `Diameter` and `Centers` in one pass. |
| `EdgeConnectivity()`, `VertexConnectivity()` | undirected | `int`. |
| `ConnectivityResilience()` | undirected | `ConnectivityResilienceResult<TVertex>`: `IsConnected`, `EdgeConnectivity`, `VertexConnectivity`. |

## Degrees

The degree of a vertex counts the edges that touch it. A self-loop counts twice in an undirected graph, because both of its ends touch the vertex; in a directed graph it counts once as incoming and once as outgoing. Asking for the degree of a vertex that is not in the graph returns 0. The dictionaries hold every vertex, including those with degree 0.

## Distances

Distances are shortest-path costs, using the weight selector, which returns `double`. Weights must be finite and non-negative; otherwise the methods throw `ArgumentOutOfRangeException` on `weight`. The selector is called once for every edge, before any search starts. A weight is checked when a search reaches its edge, so `Eccentricity(source, weight)` does not throw for a bad weight that `source` cannot reach; `DistanceMetrics`, `Radius` and `Diameter` search from every vertex, so they do. To count edges instead of weights, pass `edge => 1.0`. On a directed graph, distances follow the arrows. `Eccentricity` throws `ArgumentException` when the vertex is not in the graph.

The centers are the vertices whose eccentricity equals the radius: the best places for a hub when what matters is the longest trip.

When a vertex cannot reach every other vertex, its eccentricity is `double.PositiveInfinity`. On a graph that is not connected every eccentricity is infinite, and so are the radius and the diameter; then every vertex ties as a center. On a directed graph, a finite diameter needs every vertex to reach every other along the arrows, so a chain or a directed acyclic graph has an infinite diameter, while a vertex that reaches everything keeps a finite eccentricity. A graph with a single vertex has eccentricity, radius and diameter 0. Infinity means that some vertex cannot be reached, not that a distance is very large: check connectivity first, for example with `graph.ConnectedComponents().ComponentCount == 1` on an undirected graph, or measure each component separately. The methods never throw for a graph that is not connected.

`Radius`, `Diameter` and `DistanceMetrics` take an optional `CancellationToken` as their last argument, checked before each search; a canceled call throws `OperationCanceledException`. From 32 vertices, on a machine with more than one processor, they run the searches in parallel. Each search writes only its own eccentricity, so the result is the same as on one processor, and a bad weight raises the same exception.

## Connectivity

The edge connectivity of an undirected graph is the smallest number of edges whose removal disconnects it; the vertex connectivity is the smallest number of vertices. Both are 0 for a graph that is not connected. The edge connectivity is 1 when the graph has a bridge, and the vertex connectivity is 1 when it has a cut vertex. A complete graph on `n` vertices has vertex connectivity `n − 1`. `ConnectivityResilience` returns both numbers and `IsConnected`. A graph with a single vertex counts as connected, with both numbers 0. Both numbers are capped at the smallest degree, where a self-loop counts two: in a multigraph the vertex connectivity of a complete graph can therefore exceed `n − 1`. The three methods take an optional `CancellationToken` as their last argument, checked between maximum flows.

## Complexity

| Method | Time |
|---|---|
| `Degree`, `InDegree`, `OutDegree` | `O(1)`, or the degree of the vertex for `Degree`, once the adjacency snapshot exists; building it costs `O(V + E)` once per change to the graph |
| `Degrees`, `InDegrees`, `OutDegrees` | `O(V + E)` |
| `Eccentricity` | One Dijkstra run: `O((V + E) log V)` |
| `Radius`, `Diameter`, `DistanceMetrics` | One Dijkstra run per vertex: `O(V · (V + E) log V)`, spread over the processors from 32 vertices on |
| `EdgeConnectivity`, `VertexConnectivity`, `ConnectivityResilience` | One maximum flow per vertex for the edge connectivity, and one per non-adjacent pair among the first κ + 1 vertices for the vertex connectivity (Even's algorithm), each stopping at the minimum degree δ: `O(δ² · V · (V + E))` |

The connectivity methods are meant for graphs of up to a few hundred vertices. For a quick check of a large graph, look for [bridges and cut vertices](STRUCTURE_ANALYSIS.md) first: when there are any, the connectivity is at most 1.

## See also

- [Ranking](RANKING.md) for PageRank, closeness and betweenness
- [Shortest paths](SHORTEST_PATHS.md)
- [Graph theory: measurements and connectivity](graph-theory/measurements-and-connectivity.md)
