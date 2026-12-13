---
title: Net.Code.Graph
layout: home
description: A fast, friendly graph library for modern .NET. Learn graph theory, use the library and the graph tool, and try it all in your browser.
---

<div class="home">
<section class="hero">
<div class="wrap">
<div>
<span class="badge"><b>0.x alpha</b> · .NET 11 · MIT</span>
<h1>Graphs for .NET, <em>fast and friendly</em>.</h1>
<p>Describe a graph in a few lines and ask it questions in one call: the cheapest route between two depots, which services fail when one goes down, the order in which to build a set of projects. Then look at the answer, in an interactive view computed by the same library.</p>
<div class="actions">
<a class="button primary large" href="QUICKSTART.html">Get started</a>
<a class="button large" href="playground/">Open the playground</a>
<a class="button large" href="graph-theory/">Learn graph theory</a>
</div>
<div class="install code-block"><code>dotnet add package Net.Code.Graph --prerelease</code><button type="button" class="copy" aria-label="Copy command">Copy</button></div>
</div>
<div>

```dot live bare from=Amsterdam to=Milan height=460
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

</div>
</div>
</section>

<section>
<div class="wrap">
<h2>Pick your way in</h2>
<p class="lead">This site is a course in graph theory and the documentation of the library at the same time. Every concept comes with a graph you can click, the C# that answers the question and the command that does the same from a terminal.</p>
<div class="cards">
<a class="card" href="graph-theory/"><span class="eyebrow">New to graphs</span><h3>Learn graph theory</h3><p>Eleven short chapters. Each one starts from a question a business would ask and ends with the answer, in code and in a live graph.</p><span class="more">Start the course →</span></a>
<a class="card" href="QUICKSTART.html"><span class="eyebrow">Know your graphs</span><h3>Use the library</h3><p>Build a graph, run traversals, shortest paths, components, spanning trees and flows, and read and write GraphML.</p><span class="more">Read the quickstart →</span></a>
<a class="card" href="GRAPH_CLI.html"><span class="eyebrow">From a terminal</span><h3>The graph tool</h3><p>Inspect, convert and analyse GraphML, DOT and GML files, and open any of them as an interactive page with one command.</p><span class="more">See the commands →</span></a>
<a class="card" href="playground/"><span class="eyebrow">Nothing to install</span><h3>The playground</h3><p>The library compiled to WebAssembly. Type a graph, ask a question and get the answer with the C# and the command that give it.</p><span class="more">Open the playground →</span></a>
</div>
</div>
</section>

<section class="band">
<div class="wrap split">
<div>
<h2>One question, three ways</h2>
<p class="lead">What is the cheapest route from warehouse A to customer zone F? Ask the library, ask the graph tool, or click it in the view. All three run the same Dijkstra implementation.</p>

```csharp tab="C#"
using Net.Code.Graph;

var routes = Graph.CreateDirected<string, Route>(
[
    new("A", "B", 2), new("A", "C", 6), new("B", "C", 2),
    new("B", "D", 2), new("C", "D", 2), new("C", "E", 4),
    new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
]);

var cheapest = routes.ShortestPath("A", "F", route => route.Cost);
Console.WriteLine(cheapest); // A -> B -> D -> E -> F (cost 6)

record Route(string Source, string Target, int Cost) : IEdge<string>;
```

```bash tab="Command line"
graph run shortest-path --input route-map.dot --source A --target F
graph view route-map.dot
```

</div>
<div>

```dot live from=A to=F height=380
digraph RouteMap {
  graph [label="Weighted routes with node heuristic 'h'"];

  A [h=6];
  B [h=4];
  C [h=4];
  D [h=2];
  E [h=1];
  F [h=0];

  A -> B [weight=2];
  A -> C [weight=6];
  B -> C [weight=2];
  B -> D [weight=2];
  C -> D [weight=2];
  C -> E [weight=4];
  D -> E [weight=1];
  D -> F [weight=7];
  E -> F [weight=1];
}
```

</div>
</div>
</section>

<section>
<div class="wrap">
<h2>What is in the box</h2>
<p class="lead">Every algorithm is an extension method that <code>using Net.Code.Graph;</code> brings into scope. Shortest paths and spanning trees work in the weight type you choose, such as <code>int</code>, <code>double</code> or <code>decimal</code>; flow and distance measurements use <code>double</code>. Results are plain objects you can inspect, print and test. The <a href="ALGORITHMS.html">algorithm catalogue</a> lists every method on one page.</p>
<div class="cards">
<a class="card" href="TRAVERSAL.html"><h3>Traversal</h3><p>Breadth-first and depth-first search from a start vertex, in a deterministic order.</p></a>
<a class="card" href="SHORTEST_PATHS.html"><h3>Shortest paths</h3><p>Dijkstra, A*, Bellman-Ford with negative cycles, DAG paths, Floyd-Warshall and Johnson.</p></a>
<a class="card" href="IMPLICIT_SEARCH.html"><h3>Implicit search</h3><p>Search graphs you never build: puzzles, grids and state spaces, generated on demand.</p></a>
<a class="card" href="STRUCTURE_ANALYSIS.html"><h3>Structure</h3><p>Topological order, weak and strong components, cut vertices, bridges and Eulerian paths.</p></a>
<a class="card" href="MINIMUM_SPANNING_TREES.html"><h3>Spanning trees</h3><p>Kruskal and Prim minimum spanning forests, with any weight type.</p></a>
<a class="card" href="MAX_FLOW_MIN_CUT.html"><h3>Flow</h3><p>Edmonds-Karp maximum flow, with the minimum cut that limits it.</p></a>
<a class="card" href="MATCHING_AND_COLORING.html"><h3>Matching and coloring</h3><p>Greedy and Hopcroft-Karp matching, greedy vertex coloring.</p></a>
<a class="card" href="MEASUREMENTS.html"><h3>Measurements</h3><p>Degrees, eccentricity, radius, diameter and centers, edge and vertex connectivity.</p></a>
<a class="card" href="RANKING.html"><h3>Ranking</h3><p>PageRank, closeness and betweenness centrality.</p></a>
<a class="card" href="GRAPHML.html"><h3>Files and views</h3><p>GraphML in the library; DOT and GML in the graph tool; an interactive HTML view for any graph.</p></a>
</div>
</div>
</section>

<section class="band">
<div class="wrap">
<h2>Fast, and measured</h2>
<p class="lead">On a graph of 100,000 vertices and 400,000 edges, compared with QuikGraph 2.5.0 in BenchmarkDotNet, while allocating a fraction of the memory.</p>
<div class="stats">
<div class="stat"><b>13×</b><span>faster breadth-first search</span></div>
<div class="stat"><b>8×</b><span>faster Dijkstra</span></div>
<div class="stat"><b>9.8×</b><span>faster strongly connected components</span></div>
<div class="stat"><b>3.9×</b><span>faster Prim minimum spanning tree</span></div>
</div>
<p>Building the graph is 1.8 times faster but allocates more. <a href="PERFORMANCE.html">Performance</a> has every number, the method and the known gaps.</p>
</div>
</section>

<section>
<div class="wrap split">
<div>
<h2>Learn graph theory by doing</h2>
<p class="lead">The course explains each idea from a concrete question, then answers it three ways: in C#, with the graph tool and in a live graph on the page. Edit any example in the playground to see what changes.</p>
<p><a class="button primary" href="graph-theory/">Start with the introduction</a></p>
</div>
<div>
<ol class="chapters">
<li><a href="graph-theory/01-core-concepts.html">Vertices and edges</a></li>
<li><a href="graph-theory/02-modeling-graphs-in-net-code-graph.html">Modeling a graph</a></li>
<li><a href="graph-theory/03-traversal-and-reachability.html">Traversal and reachability</a></li>
<li><a href="graph-theory/04-shortest-paths.html">Shortest paths</a></li>
<li><a href="graph-theory/05-cli-practice-lab.html">Practice lab</a></li>
<li><a href="graph-theory/06-types-of-graphs.html">Types of graphs</a></li>
<li><a href="graph-theory/07-graph-representations.html">Representations</a></li>
<li><a href="graph-theory/08-walks-paths-and-cycles.html">Walks, paths and cycles</a></li>
<li><a href="graph-theory/09-graph-measurements-and-connectivity.html">Measurements and connectivity</a></li>
<li><a href="graph-theory/10-cut-vertices-bridges-and-matchings.html">Weak points and matchings</a></li>
<li><a href="graph-theory/11-advanced-concepts-and-algorithm-roadmap.html">Beyond the basics</a></li>
</ol>
</div>
</div>
</section>
</div>
