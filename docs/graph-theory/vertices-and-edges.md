# Vertices and edges

A graph describes things and the connections between them: services and the calls between them, people and their friendships, cities and the roads that join them. The things are the vertices of the graph, and the connections are its edges. With these two words and a few more, defined below, you can already ask a useful question of a small system: which services must run for a web shop to work.

## Vertices, edges and direction

A graph `G = (V, E)` is a set of vertices `V` and a set of edges `E`. A vertex (also called a node) stands for one thing: a service, a person, a city, a task. An edge connects two vertices and stands for one relation between them. When the relation has a direction, such as "calls", "depends on" or "flows to", the graph is directed and each edge points from a source to a target, written `A -> B`. When the relation is mutual, such as "is friends with" or "is connected by road to", the graph is undirected and each edge is written `A -- B`.

The two graphs below show the difference. The first is undirected: a friendship goes both ways, so the lines have no arrows. The second is directed: `WebApp` needs `Api`, but `Api` does not need `WebApp`. Click a vertex in either graph to see everything it can reach; in the directed graph, reaching only follows the arrows.

```dot live from=Alice height=340
graph SocialNetwork {
  graph [label="Undirected social connections"];

  Alice -- Bob;
  Alice -- Carol;
  Bob -- Diana;
  Carol -- Erin;
  Diana -- Frank;
  Erin -- Frank;
}
```

```dot live from=WebApp height=340
digraph DependencyDag {
  graph [label="Directed acyclic dependency graph"];

  WebApp -> Api;
  WebApp -> Auth;
  Api -> Domain;
  Auth -> Domain;
  Domain -> Persistence;
}
```

A few more terms recur throughout the course. Two vertices joined by an edge are adjacent, and the edge is incident to both. The degree of a vertex is the number of edges that touch it; in a directed graph it splits into the in-degree (edges arriving) and the out-degree (edges leaving). A path is a route through the graph: a sequence of vertices in which each one is joined to the next by an edge, and no vertex appears twice. A cycle is a route that comes back to where it started without using any vertex or edge twice on the way. [Walks, paths and cycles](walks-paths-and-cycles.md) makes these definitions exact.

These definitions decide which questions make sense. A build order only exists when the dependency graph has no cycle. Two people are in the same friend group when a path joins them, whichever way the edges were written, but a service is affected by an outage only when a path of dependencies leads to the failed service in the right direction. Direction therefore decides which questions you can ask of the graph.

## Writing the graph in code

`Graph.CreateUndirected` and `Graph.CreateDirected` take the edges as a collection expression. With only vertex names, an edge is a `(source, target)` pair:

```csharp
using Net.Code.Graph;

var friendships = Graph.CreateUndirected<string>(
[
    ("Alice", "Bob"),
    ("Alice", "Carol"),
    ("Bob", "Diana"),
    ("Carol", "Erin"),
    ("Diana", "Frank"),
    ("Erin", "Frank"),
]);

var dependencies = Graph.CreateDirected<string>(
[
    ("WebApp", "Api"),
    ("WebApp", "Auth"),
    ("Api", "Domain"),
    ("Auth", "Domain"),
    ("Domain", "Persistence"),
]);

Console.WriteLine($"{friendships.VertexCount} people, {friendships.EdgeCount} friendships"); // 6 people, 6 friendships
Console.WriteLine($"{dependencies.VertexCount} services, {dependencies.EdgeCount} dependencies"); // 5 services, 5 dependencies
```

The vertices come from the edges, so you rarely add them yourself; `AddVertex` adds one that has no edges yet. Vertices are compared with their type's equality, so two strings with the same text are the same vertex. Keep vertex identity stable: if the value used as a vertex changes after it is added, the graph can no longer find it.

## Which services must run

The web shop is `WebApp`. The services it needs, directly or through others, are every vertex reachable from `WebApp` along the arrows, which a breadth-first traversal lists:

```csharp
using Net.Code.Graph;

var dependencies = Graph.CreateDirected<string>(
[
    ("WebApp", "Api"),
    ("WebApp", "Auth"),
    ("Api", "Domain"),
    ("Auth", "Domain"),
    ("Domain", "Persistence"),
]);

var reached = dependencies.BreadthFirst("WebApp");
Console.WriteLine(string.Join(", ", reached)); // WebApp, Api, Auth, Domain, Persistence
Console.WriteLine(dependencies.OutDegree("WebApp")); // 2
```

All four other services must run. `WebApp` calls two of them directly, its out-degree; it reaches `Domain` and `Persistence` through those two.

The `graph` tool answers the same questions from a file. Download [social-network.dot](dot/social-network.dot) and [dependency-dag.dot](dot/dependency-dag.dot), then ask it to describe each graph:

```bash
graph inspect --input social-network.dot
graph inspect --input dependency-dag.dot --json
```

`inspect` reports whether the graph is directed and how many vertices and edges it has. When those numbers match what you meant to write down, the model is ready for the algorithms of the next chapters.

## Try it

Open the [social network in the playground](https://co-creative.github.io/netgraph/playground/?sample=social-network&ask=components) and add a person with no friends, such as a line `Grace;`. The playground now reports two components: everyone who is connected, and Grace on her own. Then add `Grace -- Frank;` and watch the second component disappear.

In the [dependency graph](https://co-creative.github.io/netgraph/playground/?sample=dependency-dag&ask=bfs&from=Auth), choose `Auth` as the start. Only `Domain` and `Persistence` are reachable: the arrows decide what an outage in each service can affect.
