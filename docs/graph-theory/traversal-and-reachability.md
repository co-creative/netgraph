# Traversal and reachability

When the `Domain` service in the graph below fails, which of the other services stop working, and in what order? A traversal answers it: it visits every vertex that can be reached from a start vertex. The two classic traversals visit the same vertices in a different order, and the order separates the services that fail at once from those that fail later.

## Layers and chains

Traversal visits every vertex that can be reached from a start vertex, each exactly once. The two classic traversals differ in the order of the visit.

Breadth-first search (BFS) explores in layers. It first visits every neighbor of the start, then every neighbor of those, and so on outward, so it reaches vertices in order of their distance in edges. Ask it "what breaks if this fails?" and it answers in the order the failure spreads: direct dependants first, then theirs. It also finds the path with the fewest edges to every vertex it reaches.

Depth-first search (DFS) follows one chain as far as it goes before it backs up and tries the next. It reaches deep vertices early, which makes it the engine behind questions about structure: is there a cycle, what is a valid build order, which vertices hold the graph together. The algorithms of later chapters, such as topological sorting and cut vertices, are depth-first searches with bookkeeping.

On a graph stored as adjacency lists, both run in `O(|V| + |E|)` time and need `O(|V|)` extra memory for the vertices they have seen. They differ only in the order in which they visit vertices.

Click `WebApp` in the graph below and the highlight spreads outward: it reaches `Api` and `Auth` first, then `Domain`, then `Persistence`, exactly in breadth-first order.

```dot live from=WebApp height=360
digraph DependencyDag {
  graph [label="Directed acyclic dependency graph"];

  WebApp -> Api;
  WebApp -> Auth;
  Api -> Domain;
  Auth -> Domain;
  Domain -> Persistence;
}
```

## Traversals in code

Direction matters here. An edge `WebApp -> Api` means "WebApp needs Api", so following the arrows from a service lists what it depends on. To list what a failure affects, follow the arrows backwards, or build the graph with edges that mean "is needed by".

```csharp
using Net.Code.Graph;

var needs = Graph.CreateDirected<string>(
[
    ("WebApp", "Api"),
    ("WebApp", "Auth"),
    ("Api", "Domain"),
    ("Auth", "Domain"),
    ("Domain", "Persistence"),
]);

Console.WriteLine(string.Join(" -> ", needs.BreadthFirst("WebApp"))); // WebApp -> Api -> Auth -> Domain -> Persistence
Console.WriteLine(string.Join(" -> ", needs.DepthFirst("WebApp"))); // WebApp -> Api -> Domain -> Persistence -> Auth
```

Breadth-first visits `Auth` second, because it is one step from `WebApp`. Depth-first visits it last, because it first follows `Api` all the way down to `Persistence`.

## The blast radius of Domain

Which services break, and in which order, when `Domain` fails? Reverse the edges so that they point from a service to the services that need it, then traverse from `Domain`:

```csharp tab="C#"
using Net.Code.Graph;

var needs = Graph.CreateDirected<string>(
[
    ("WebApp", "Api"),
    ("WebApp", "Auth"),
    ("Api", "Domain"),
    ("Auth", "Domain"),
    ("Domain", "Persistence"),
]);

var neededBy = Graph.CreateDirected<string>(needs.Edges.Select(edge => new Edge<string>(edge.Target, edge.Source)));

var impact = neededBy.BreadthFirst("Domain");
Console.WriteLine(string.Join(" -> ", impact)); // Domain -> Api -> Auth -> WebApp
```

```bash tab="Command line"
graph run traversal --input dependency-dag.dot --start Domain --reverse
# visitOrder: Domain -> Api -> Auth -> WebApp
```

`Api` and `Auth` break immediately, `WebApp` one step later; `Persistence` keeps running, because nothing it needs has failed. On the command line, `--reverse` follows every edge backwards, so it gives the same answer from [dependency-dag.dot](dot/dependency-dag.dot) without writing a second file.

## Try it

Open the dependency graph in the [playground with breadth-first order](https://co-creative.github.io/netgraph/playground/?sample=dependency-dag&ask=bfs&from=WebApp) and add the edge `Auth -> Persistence;`. Breadth-first order stays the same, because `Persistence` was already visited last, but click `WebApp` in the view: `Persistence` is now highlighted one step earlier, in the same layer as `Domain`. Depth-first order does not change either, because it reaches `Persistence` through `Api` before it looks at `Auth`; choose `Auth` as the start to see the new edge used.
