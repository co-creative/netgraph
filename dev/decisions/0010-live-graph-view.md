# ADR 0010: Live graph view, opt-in next to the static page

## Context

ADR 0004 made the graph view one static HTML file and precomputed routes, a shortest-path tree for every source vertex, up to `RouteVertexLimit` (400) vertices. Above that limit a click only inspects a vertex. ADR 0004 named a live mode, then called `graph view --serve`, as the way to lift the limit without reimplementing the algorithms in JavaScript. Large graphs also drew too slowly with the 2D canvas: measured before this change in Microsoft Edge on an Intel Arc 140V, a 20,000-vertex graph ran at under 1 frame per second while its layout settled and 3.6 while panning, and a 100,000-vertex graph took seconds per frame.

## Decision

`graph view <file> --live` (the option is `--live`, not the `--serve` that ADR 0004 anticipated) and `GraphViewServer.Start(graph, options)` serve the same page from a small HTTP server inside the process. The page sees `routes.live` in its data and asks `tree?from=<index>` for one source when a vertex is clicked; the answer has the format of one row of the static route data, so the wave, the reach count and routes to every target work unchanged. The static page stays the default.

The server is a minimal HTTP/1.1 implementation on `TcpListener`, not `HttpListener` or Kestrel: it adds no dependency, binds `127.0.0.1` on a port the operating system chooses, and needs no URL reservation on Windows. It answers only under a random 128-bit path segment, compared in constant time, checks that the `Host` header is `127.0.0.1:<port>` (against DNS rebinding), sends no CORS headers, accepts only `GET` and `HEAD`, and serves nothing but the page and trees. The graph is indexed once, and the page and the server share that indexing, so edge and vertex indices in an answer match the page.

Distances come from the library's Dijkstra, or Bellman-Ford when a directed graph has a negative weight. The library exposes paths, not parent arrays, and building a path per vertex costs O(V × depth); the server therefore rebuilds the parent edges with a breadth-first search over tight edges (those with `d(u) + w = d(v)`), which costs O(V + E) and cannot form a parent cycle even when zero-weight cycles make several edges tight. On ties the live tree can pick a different, equally short route than the static page. A static page turns routes off when the graph has any negative cycle; the live page decides per source, because finding every negative cycle up front is not affordable at the sizes live mode exists for: routes from a vertex that can reach a negative cycle are refused with that reason, and routes from other vertices work.

The page chooses its renderer from `GraphViewOptions.Renderer`: `Automatic` uses WebGL 2 from `WebGLThreshold` vertices plus edges on, and falls back to the 2D canvas when WebGL 2 is missing or the context is lost. Edges and vertices are instanced quads; labels, rings, arrows, self-loops and the route pulse stay on a transparent 2D canvas above, so both renderers share that code. From 3,000 vertices the force layout runs in a worker created from the page's own script, so panning and clicking stay responsive while it settles.

## Consequences

Live mode works only while the command runs, and only on the machine that runs it; the static file remains the thing to attach to a ticket. A click on a live page costs one shortest-path search on the server (about a third of a second at 100,000 vertices, measured on the same laptop). The page still lays out every vertex in the browser: in the same measurement, the 100,000-vertex graph drew at about 40 frames per second while its layout settled, which took about two minutes, and at 60 frames per second once it had; 20,000 vertices settled in 21 seconds at 60 frames per second.
