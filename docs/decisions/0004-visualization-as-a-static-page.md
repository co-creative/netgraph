# ADR 0004: Visualization as a self-contained static page

## Context

Phase `P20` asks for a graph viewer that is easy to start and impressive to use, reachable with one command from the `graph` tool. Its most interactive feature, clicking two vertices to see the route between them, needs shortest-path results at view time. Those results can come from the library in two ways: precomputed when the page is generated, or computed on demand by a local server that the page calls. Reimplementing the algorithms in JavaScript was ruled out, because the view should show what Net.Code.Graph computes, not a second implementation that could disagree with it.

## Decision

The first version generates one static HTML file. All analyses (components, strongly connected components, PageRank, articulation points and bridges, topological layers, minimum spanning tree, coloring) run in C# and are embedded as JSON. For routes, the generator stores a shortest-path tree for every source vertex as two V × V arrays, parent edge and distance, encoded in base64. Because that grows with the square of the vertex count, routes are precomputed only up to `RouteVertexLimit` (400 by default, about 1.7 MB of route data); above it, the page turns routes off, says why, and keeps every other view.

The page carries its own script and styles, loads nothing from the network, and is produced by a separate package, `Net.Code.Graph.Visualization`, so the core library stays free of presentation code. Graph data sits in a `<script type="application/json">` block serialized with the default `System.Text.Json` encoder, which escapes `<`, `>` and `&`, so no vertex label can end the script element.

## Consequences

The file works offline, can be attached to a ticket or opened on another machine, and needs no port, firewall prompt or running process. Tests can check the generated data directly against the library.

Graphs above the route limit lose interactive routing. A live mode, in which `graph view --serve` answers route queries with the library from a local server, is tracked as `P20.4` and can be added without changing the page's data format for everything else.
