# What's next

This page lists planned work. It has no dates, and the order can change; the [release notes](RELEASE_NOTES.md) list what has shipped. If something you need is missing, open an issue on [GitHub](https://github.com/jhgbrt/graph/issues).

## Algorithms

Exact answers to hard problems, such as a Hamiltonian cycle or the smallest number of colors, need a contract that general algorithms do not: a time limit and a best answer so far. They will be added only with that contract. For other hard problems the library already offers fast heuristics, such as traveling salesman tours, Kernighan–Lin bisection and an approximate vertex cover, and a maximum clique search that can be cancelled.

## Speed and memory

Every algorithm family runs on the id-indexed core described in [Performance](PERFORMANCE.md). A benchmark against rustworkx, igraph and NetworKit, on standard graphs from the SNAP and GAP collections, will put the numbers in a wider context.

## The graph view

The [interactive graph view](VISUALIZATION.md) draws with the browser's 2D canvas, which stays smooth up to a few thousand edges. For larger graphs, a renderer that uses the graphics card is planned, together with a live mode in which `graph view` keeps running and answers route questions with the library, instead of the page computing them.
