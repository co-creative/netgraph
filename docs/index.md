---
title: Net.Code.Graph
layout: home
description: A graph library for .NET 11, with a command-line tool, a graph theory course and a playground in the browser.
---

<div class="home">
<section class="hero">
<div class="wrap">
<div>
<span class="badge"><b>{{version}}</b> · .NET 11 · MIT</span>
<h1>Graphs for .NET, <em>fast and friendly</em>.</h1>
<p>Build a graph from a list of edges and get an answer in one call: the cheapest route between two depots, the services that fail when one goes down, the order in which to build a set of projects. <code>graph view</code> draws the same answer in an interactive page.</p>
<div class="actions">
<a class="button primary large" href="QUICKSTART.html">Get started</a>
<a class="button large" href="playground/">Open the playground</a>
<a class="button large" href="graph-theory/">Learn graph theory</a>
</div>
<div class="install code-block"><code>dotnet add package Net.Code.Graph</code><button type="button" class="copy" aria-label="Copy command">Copy</button></div>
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
<p class="lead">This site has two parts: a graph theory course and the library documentation. Each chapter of the course pairs a graph you can click with the C# and the <code>graph</code> command that answer its question. Starting from a problem instead? <a href="PROBLEMS.html">Typical graph problems</a> points to the page that answers it. Working with a coding agent? <a href="AI_AGENTS.html">Using the graph command from an agent</a> shows how it calls the <code>graph</code> tool and reads its answers.</p>
<div class="cards">
<a class="card" href="graph-theory/"><span class="eyebrow">New to graphs</span><h3>Learn graph theory</h3><p>Eleven short chapters, each with live graphs to click and a worked example in C# and on the command line.</p><span class="more">Start the course →</span></a>
<a class="card" href="QUICKSTART.html"><span class="eyebrow">Know your graphs</span><h3>Use the library</h3><p>Build a graph, run traversals, shortest paths, components, spanning trees and flows, and read and write GraphML.</p><span class="more">Read the quickstart →</span></a>
<a class="card" href="CLI.html"><span class="eyebrow">From a terminal</span><h3>The graph tool</h3><p>Inspect, convert and analyze GraphML, DOT, GML and JSON Graph Format files and edge lists, turn .NET solutions into graphs, and open any graph as an interactive page with one command.</p><span class="more">See the commands →</span></a>
<a class="card" href="playground/"><span class="eyebrow">Nothing to install</span><h3>The playground</h3><p>The library running in your browser through WebAssembly. Type a graph and ask a question; the page shows the answer, the C# and the <code>graph</code> command that produce it.</p><span class="more">Open the playground →</span></a>
</div>
</div>
</section>

<section class="band">
<div class="wrap split">
<div>
<h2>One question in the library, the tool and the view</h2>
<p class="lead">The cheapest route from warehouse A to customer zone F, computed in C#, with <code>graph run shortest-path</code>, or by clicking two vertices in the view. All three use the same Dijkstra implementation.</p>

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
<h2>Algorithms</h2>
<p class="lead">Every algorithm is an extension method that <code>using Net.Code.Graph;</code> brings into scope. Shortest paths and spanning trees work in the weight type you choose, such as <code>int</code>, <code>double</code> or <code>decimal</code>; flow and distance measurements use <code>double</code>. Results are immutable objects, so they can be kept, compared and asserted in tests. The <a href="ALGORITHMS.html">algorithm catalog</a> lists every method on one page.</p>
<div class="cards">
<a class="card" href="TRAVERSAL.html"><h3>Traversal</h3><p>Breadth-first and depth-first search from a start vertex, in a deterministic order, and seeded random walks.</p></a>
<a class="card" href="SHORTEST_PATHS.html"><h3>Shortest paths</h3><p>Dijkstra from one or both ends, A*, Bellman-Ford with negative cycles, DAG paths, Floyd-Warshall, Johnson and the k shortest paths.</p></a>
<a class="card" href="IMPLICIT_SEARCH.html"><h3>Implicit search</h3><p>Search graphs you never build: puzzles, grids and state spaces, generated on demand.</p></a>
<a class="card" href="STRUCTURE_ANALYSIS.html"><h3>Structure</h3><p>Topological order, components, condensation, transitive closure and reduction, lowest common ancestors, cut vertices, bridges and Eulerian paths.</p></a>
<a class="card" href="MINIMUM_SPANNING_TREES.html"><h3>Spanning trees</h3><p>Kruskal and Prim minimum spanning forests, with any weight type.</p></a>
<a class="card" href="MAX_FLOW_MIN_CUT.html"><h3>Flow</h3><p>Edmonds-Karp maximum flow, with the minimum cut that limits it.</p></a>
<a class="card" href="MATCHING_AND_COLORING.html"><h3>Matching and coloring</h3><p>Greedy and Hopcroft-Karp matching, greedy vertex coloring.</p></a>
<a class="card" href="CLIQUES.html"><h3>Cliques and covers</h3><p>Maximal and maximum cliques (Bron–Kerbosch), and a vertex cover at most twice the smallest.</p></a>
<a class="card" href="TOURS_AND_PARTITIONS.html"><h3>Tours and partitions</h3><p>Traveling salesman tours by nearest neighbor and 2-opt, and Kernighan–Lin bisection.</p></a>
<a class="card" href="EXACT_ANSWERS.html"><h3>Exact answers</h3><p>The fewest colors, Hamiltonian cycles and shortest tours, with a time limit and the best answer so far.</p></a>
<a class="card" href="ISOMORPHISM.html"><h3>Isomorphism</h3><p>Whether two graphs are the same up to renaming, and every place a pattern occurs (VF2).</p></a>
<a class="card" href="MEASUREMENTS.html"><h3>Measurements</h3><p>Degrees, eccentricity, radius, diameter and centers, edge and vertex connectivity.</p></a>
<a class="card" href="RANKING.html"><h3>Ranking</h3><p>PageRank, closeness and betweenness centrality.</p></a>
<a class="card" href="COMMUNITIES.html"><h3>Communities</h3><p>Leiden, Louvain and label propagation, scored by modularity.</p></a>
<a class="card" href="GRAPHML.html"><h3>Files and views</h3><p>GraphML, DOT, GML, JSON Graph Format and edge lists in the library and the graph tool; an interactive HTML view for any graph.</p></a>
</div>
</div>
</section>

<section class="band">
<div class="wrap">
<h2>Performance against QuikGraph</h2>
<p class="lead">Queries on a random directed graph of 100,000 vertices and 400,000 edges that is already built, against QuikGraph 2.5.0, measured with BenchmarkDotNet. The warm queries allocate 8 to 11 percent of the memory QuikGraph allocates.</p>
<div class="stats">
<div class="stat"><b>13×</b><span>faster breadth-first search</span></div>
<div class="stat"><b>8×</b><span>faster Dijkstra</span></div>
<div class="stat"><b>9.8×</b><span>faster strongly connected components</span></div>
<div class="stat"><b>3.9×</b><span>faster Prim minimum spanning tree</span></div>
</div>
<p>Building the graph is 2.7 times faster and allocates 0.76 times as much memory; building and running one query is 4.1 to 6.4 times faster. <a href="PERFORMANCE.html">Performance</a> lists every scenario, the method and the known gaps.</p>
</div>
</section>

<section>
<div class="wrap split">
<div>
<h2>Learn graph theory by doing</h2>
<p class="lead">Every chapter has live graphs to click, and every example opens in the playground, where you can change the graph and see the answer change with it.</p>
<p><a class="button primary" href="graph-theory/">Start with the introduction</a></p>
</div>
<div>
<ol class="chapters">
<li><a href="graph-theory/vertices-and-edges.html">Vertices and edges</a></li>
<li><a href="graph-theory/modeling-a-graph.html">Modeling a graph</a></li>
<li><a href="graph-theory/types-of-graphs.html">Types of graphs</a></li>
<li><a href="graph-theory/representations.html">Representations</a></li>
<li><a href="graph-theory/traversal-and-reachability.html">Traversal and reachability</a></li>
<li><a href="graph-theory/shortest-paths.html">Shortest paths</a></li>
<li><a href="graph-theory/walks-paths-and-cycles.html">Walks, paths and cycles</a></li>
<li><a href="graph-theory/measurements-and-connectivity.html">Measurements and connectivity</a></li>
<li><a href="graph-theory/weak-points-and-matchings.html">Weak points and matchings</a></li>
<li><a href="graph-theory/beyond-the-basics.html">Beyond the basics</a></li>
<li><a href="graph-theory/practice-lab.html">Practice lab</a></li>
</ol>
</div>
</div>
</section>
</div>
