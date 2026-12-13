# Practice Lab

Before a release, is the routing and dependency data in the source files sound enough for a go or no-go decision? A missing edge or a reversed arrow does not crash anything; it quietly produces a wrong route or a wrong build order. The cheapest place to catch it is before the data reaches production, with a few checks you can repeat on every change.

## The idea

The fastest way to learn graphs, and to trust the graphs you build, is a short loop: look at the graph, change one thing, ask again, and explain what changed. Each turn of the loop separates two kinds of mistake that look alike from the outside: a modeling mistake, where the graph is not what you meant, and an algorithm mistake, where the question is not what you meant. Almost every surprise in graph work turns out to be the first kind.

This last chapter puts the course together and runs the loop twice: once in the playground, where it takes seconds and needs nothing installed, and once with the `graph` tool on files.

## The loop in the playground

Open the [route map in the playground](https://jhgbrt.github.io/graph/playground/?sample=route-map&from=A&to=F). The editor on the left holds the graph in DOT, the language of Graphviz; the view on the right is the same interactive view as on these pages; and the panel below the editor answers a question about the graph, with the C# and the command line that give the same answer.

1. Read the status line. It says how many vertices and edges the playground read, whether the graph is directed and which attribute it uses as weight. If any of these is not what you expect, stop here: the rest will be wrong too.
2. Ask the question. The panel says that the shortest path from `A` to `F` is `A -> B -> D -> E -> F`, at a cost of 6, and the view highlights the same route.
3. Change one thing. Delete the line `E -> F [weight=1];`. The route now has to take `D -> F` and costs 11.
4. Explain the change before you look at anything else. If you cannot, the model is not what you think it is.

Repeat with other questions from the list. Topological order fails as soon as you add `F -> A;`, and says which vertices lie on the cycle; cut vertices and bridges show what a single failure would disconnect.

## The loop on the command line

The `graph` tool runs the same checks on files: [install it](../INSTALL.md), then download the samples [route-map.dot](dot/route-map.dot), [dependency-dag.dot](dot/dependency-dag.dot), [walks-and-cycles.dot](dot/walks-and-cycles.dot) and [cut-vertex-bridge.dot](dot/cut-vertex-bridge.dot).

Start with the shape of each graph, then look at it:

```bash
graph inspect --input route-map.dot
graph inspect --input dependency-dag.dot --json
graph view route-map.dot
```

Then ask the questions the release depends on:

```bash
graph run shortest-path --input route-map.dot --source A --target F
graph run topological-sort --input dependency-dag.dot
graph run components --input walks-and-cycles.dot --kind strong
graph run cut-vertices --input cut-vertex-bridge.dot
graph run resilience --input cut-vertex-bridge.dot --json
```

Every command can also print JSON with `--json`, which turns these checks into a step of a build pipeline that stops a release when, for example, a dependency cycle appears. [The graph tool](../GRAPH_CLI.md#in-a-build-pipeline) shows how, and lists every command, option and exit code.

## Questions to reflect on

Which of your checks are about the shape of the graph, and which are about an answer? Shape checks, such as counts and directedness, are cheap and catch most modeling mistakes, so run them first. Which mismatches between the answer you expected and the answer you got pointed at the model rather than the algorithm? And which one command would you add to your own pipeline tomorrow?
