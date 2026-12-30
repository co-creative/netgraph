<!-- Generated from docs/CHECKING_RESULTS.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# Checking results

Nobody can see that a path is the shortest or that a flow is the largest by looking at it. A certificate makes the answer checkable: a small piece of evidence that a short, separate checker validates against the graph, usually in linear time. Distances along the edges prove a shortest-path tree optimal, a cut of equal capacity proves a flow maximum, and a cycle of odd length proves that a graph cannot be split into two sides. Certificates let a person, a test or a second program trust an answer without trusting the code that computed it.

Most result types have a `Verify` method. It takes the graph to check against, and the weight or capacity selector where the algorithm used one, and returns a `VerificationResult`. `IsValid` is true when the certificate holds, `Violations` lists every rule that failed, and `Claim` says what a valid certificate proves. `Verify` doesn't throw for an invalid certificate; it reports it. The graph is an argument, not part of the result, so the check runs against the graph you have now: verifying an old result against a changed graph tells you whether the answer still holds.

## What a certificate proves

The claim says how much a valid certificate is worth. `Optimal` means the answer is the best there is, or for an order or a partition, that it is correct: no shorter path, no larger flow, no edge that goes backwards. `Feasible` means the answer satisfies the rules of the problem but may not be the best; a greedy coloring has no two neighbors with the same color, but it may use more colors than necessary. `Witnessed` means a "no" answer comes with evidence: the negative cycle that makes shortest paths meaningless, the cycle that blocks a build order, the odd cycle that makes a graph non-bipartite. `Unverifiable` is a "no" without a short proof, such as "these two graphs are not isomorphic"; it is reported as not valid, with a `NoCertificate` violation, so that it never reads as verified.

The exact searches for a [Hamiltonian cycle and the shortest tour](https://co-creative.github.io/netgraph/EXACT_ANSWERS.md) have no `Verify` method either: they prove their answers by trying everything else, which leaves no short evidence. Heuristics and approximations, such as traveling salesman tours, Kernighan–Lin bisection, the approximate vertex cover, communities and PageRank, have no `Verify` method, so nothing claims more than the algorithm proves.

## Verifying a shortest path

Dijkstra's result holds a distance and a parent edge for every vertex it reached. `Verify` checks that the source has distance zero, that following parent edges from any vertex leads back to the source, that every parent edge is tight (the distance of its target is the distance of its source plus its weight), and that no edge offers a shortcut. Together these prove every distance optimal.

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string, Route>(
[
    new("A", "B", 2), new("A", "C", 6), new("B", "C", 2),
    new("B", "D", 2), new("C", "D", 2), new("C", "E", 4),
    new("D", "E", 1), new("D", "F", 7), new("E", "F", 1),
]);

var paths = graph.Dijkstra("A", route => route.Weight);
var check = paths.Verify(graph, route => route.Weight);
Console.WriteLine(check.IsValid); // True
Console.WriteLine(check.Claim);   // Optimal

// The road from A to C gets much cheaper after the computation.
var changed = Graph.CreateDirected<string, Route>(
    [.. graph.Edges.Select(route => route is { Source: "A", Target: "C" } ? route with { Weight = 1 } : route)]);
var recheck = paths.Verify(changed, route => route.Weight);
Console.WriteLine(recheck.IsValid);          // False
Console.WriteLine(recheck.Violations[0].Kind); // EdgeConstraint

record Route(string Source, string Target, int Weight) : IEdge<string>;
```

Each violation names its `Kind`, a `Message` with the values involved, and the `Vertices` and `Edges` it concerns, here the edge from A to C, whose new weight undercuts the distance the result holds for C.

`AStar(source, goal, weight, heuristic)` stops once the goal is settled, so its result holds only some vertices. For those, `Verify` adds a frontier check: with non-negative weights, no edge that leaves the settled vertices may lead to something cheaper than the farthest settled vertex. With a heuristic of zero that check proves the settled distances, but A* with an informative heuristic settles vertices out of distance order, so its correct results can fail it. Methods that return only a path, such as `ShortestPath(source, target, weight)` and `BidirectionalShortestPath`, have no `Verify`. To certify any of these answers, verify a full `Dijkstra` run from the same source and compare the cost of the path with the certified distance, as the `graph` tool and the playground do.

## A negative cycle

When some weights are negative and a cycle has a negative total, there is no shortest path: going around the cycle once more always costs less. `BellmanFord` then reports `HasNegativeCycle`, and `NegativeCycle` holds the edges of one such cycle, in order. `Verify` checks that the edges form a closed cycle in the graph and that their weights add up to less than zero, and claims `Witnessed`.

```csharp
using Net.Code.Graph;

var graph = Graph.CreateDirected<string, Transfer>(
[
    new("A", "B", 1), new("B", "C", 1), new("C", "D", -3), new("D", "B", 1),
]);

var result = graph.BellmanFord("A", transfer => transfer.Cost);
Console.WriteLine(result.HasNegativeCycle); // True
Console.WriteLine(string.Join(" -> ", result.NegativeCycle.Select(transfer => transfer.Source))); // B -> C -> D
Console.WriteLine(result.Verify(graph, transfer => transfer.Cost)); // Verified: Witnessed

record Transfer(string Source, string Target, int Cost) : IEdge<string>;
```

`NegativeCycleVertices` keeps its earlier meaning: the ends of the edges that could still be relaxed after the last round, which are on a negative cycle or reached from one, but don't form a cycle themselves. `NegativeCycle` is the proof. `FloydWarshall` reports a negative cycle the same way; `Johnson` throws on a negative cycle instead, so its `NegativeCycle` is always empty.

## An odd cycle: two sides or not

A graph is bipartite when its vertices split into two sides with every edge between the sides, such as people and shifts, or students and exams. `Bipartition()` finds the two sides or, when there are none, a cycle of odd length, which proves that no split exists: going around it, the sides would have to alternate an odd number of times and come back wrong. The first vertex of each connected component goes to `Left`.

```csharp
using Net.Code.Graph;

var square = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "d"), ("d", "a")]);
var sides = square.Bipartition();
Console.WriteLine($"{string.Join(", ", sides.Left)} | {string.Join(", ", sides.Right)}"); // a, c | b, d
Console.WriteLine(sides.Verify(square)); // Verified: Optimal

var triangle = Graph.CreateUndirected<string>([("a", "b"), ("b", "c"), ("c", "a")]);
var odd = triangle.Bipartition();
Console.WriteLine(odd.IsBipartite);                // False
Console.WriteLine(string.Join(" - ", odd.OddCycle)); // a - b - c
Console.WriteLine(odd.Verify(triangle));           // Verified: Witnessed
```

A self-loop is an odd cycle of length one. Two colors from `GreedyColoring` also show that a graph is bipartite, but more colors prove nothing; the odd cycle does.

## What each result can prove

| Result | `Verify` arguments | Claim when valid |
|---|---|---|
| `ShortestPathResult` (`Dijkstra`, `AStar`, `ShortestPaths`) | graph, weight | `Optimal` for the settled vertices |
| `BellmanFordResult` | graph, weight | `Optimal`, or `Witnessed` with a negative cycle |
| `AllPairsShortestPathResult` (Floyd-Warshall, Johnson) | graph, weight | `Optimal`, or `Witnessed` with a negative cycle |
| `TopologicalSortResult` | graph | `Optimal` for an order, `Witnessed` for a `Cycle` |
| `ConnectedComponentsResult` | graph, and `ComponentKind.Weak` or `Strong` on a directed graph | `Optimal` |
| `MaxFlowResult` | graph, capacity | `Optimal`: the flow equals the capacity of the minimum cut |
| `MinimumSpanningForestResult` | graph, weight | `Optimal`, by the cycle property |
| `MatchingResult` | graph | `Optimal` with a `VertexCover` of equal size (Hopcroft–Karp), otherwise `Feasible` |
| `GraphColoringResult` | graph | `Feasible` |
| `ExactColoringResult` | graph | `Optimal` when its `Clique` has as many vertices as there are colors, otherwise `Feasible` |
| `IsomorphismResult` | both graphs | `Witnessed` for a mapping; "not isomorphic" is `Unverifiable` |
| `AssignmentResult` | the cost matrix | `Optimal`, by the row and column potentials |
| `BipartitionResult` | graph | `Optimal` for two sides, `Witnessed` for an odd cycle |

Several results gained members that serve as evidence. `TopologicalSortResult.Cycle` lists the vertices of one directed cycle in order, while `CycleVertices` still lists every vertex left over by Kahn's algorithm, including those that only wait for a cycle. `MatchingResult.VertexCover` is a minimum vertex cover of the same size as the matching (König's theorem), set by Hopcroft–Karp and `null` for the greedy matching. `AssignmentResult.RowPotentials` and `ColumnPotentials` are the dual values of the Hungarian algorithm, the only exact optimality proof for a weighted assignment in the library.

The checkers don't call the algorithm that produced the result, and they share no code with it, so a bug in an algorithm can't hide in its own check. Most run in O(V + E); the spanning forest check takes O(E log V), the all-pairs check O(V · E) plus the length of the reported paths, and the assignment check O(n · m).

## Floating-point costs

Integer and `decimal` costs are compared exactly. For `float`, `double` and `Half`, a sum that differs from the expected value by rounding only should not count as a violation, so the checkers accept a ≤ b when a − b ≤ ε · max(1, |a|, |b|), with ε = 10⁻⁹. Every `Verify` method that compares costs takes an optional `tolerance` argument to change ε, and each violation message states the values it compared.

## On the command line

`--verify` on a `run` command checks the answer with the same graph and weights the command used, and adds one line to the text output:

```bash
graph run shortest-path --input route-map.dot --source A --target F --verify
```

```text
algorithm: dijkstra
inputDirected: true
source: A
target: F
reachable: true
distance: 6
path: A -> B -> D -> E -> F
verification: valid (optimal)
```

`graph run bipartite` splits a graph into two sides or prints an odd cycle. On the directed walks-and-cycles sample, read as undirected, the cycle A, B, C has three vertices:

```bash
graph run bipartite --input walks-and-cycles.dot --verify
```

```text
inputDirected: true
isBipartite: false
oddCycle: A -> B -> C
verification: valid (witnessed)
```

With `--json`, the output gains two fields. `certificate` holds the evidence the checker used, with edges written as edge references (the edge's ends and its position in the input file), so another program can check it again without running the algorithm. `verification` holds `valid`, the `claim` and the `violations`, each with a `kind`, a `message`, and the `vertices` and `edges` involved. Claims and kinds are written in lower case with hyphens, such as `optimal` and `edge-constraint`.

```json
{
  "schemaVersion": 1,
  "command": "run shortest-path",
  "algorithm": "dijkstra",
  "source": "A",
  "target": "F",
  "reachable": true,
  "distance": 6,
  "path": ["A", "B", "D", "E", "F"],
  "hasNegativeCycle": false,
  "negativeCycleVertices": [],
  "certificate": {
    "algorithm": "dijkstra",
    "source": "A",
    "distances": { "A": 0, "B": 2, "C": 4, "D": 4, "E": 5, "F": 6 },
    "parentEdges": {
      "B": { "source": "A", "target": "B", "index": 0 },
      "C": { "source": "B", "target": "C", "index": 2 },
      "D": { "source": "B", "target": "D", "index": 3 },
      "E": { "source": "D", "target": "E", "index": 6 },
      "F": { "source": "E", "target": "F", "index": 8 }
    },
    "negativeCycle": []
  },
  "verification": { "valid": true, "claim": "optimal", "violations": [] }
}
```

`--verify` works on `shortest-path`, `all-pairs`, `topological-sort`, `components`, `maximal-matching`, `bipartite-matching`, `coloring`, `minimum-coloring`, `isomorphism`, `bipartite`, `max-flow`, `spanning-tree` and `assignment`. For `--algorithm astar` and `bidirectional`, which return only a path, the certificate comes from a full Dijkstra run from the source, and the tool adds a `path-cost` violation when the reported path's cost differs from the certified distance; an A* heuristic that overestimates shows up this way. The greedy matching and coloring of the tool are `feasible`, never `optimal`; `bipartite-matching` is `optimal`, proved by its vertex cover. The certificates of the newer commands are `{flows, sourceSide}` for `max-flow`, `{forest}` for `spanning-tree`, `{matching, vertexCover}` for `bipartite-matching`, `{colors, clique}` for `minimum-coloring`, `{edges, firstEdge, negativeCycle}` for `all-pairs`, and the row and column potentials for `assignment`, whose violations name a cell as an edge reference from its row to its column. The `all-pairs` certificate is a matrix laid out like `distances`: each cell holds the position in `edges` of the first edge of a shortest path from the row vertex to the column vertex, or `null` on the diagonal and where there is no path, so each edge is written once and the certificate stays about the size of the answer. Following the first edges from a vertex, with the weights from the input file, leads to each target at its reported distance, which anyone can check without the tool. On any other `run` command, `--verify` is a usage error (exit code 1) whose hint lists these commands. A certificate that fails doesn't change the exit code: the command ran, and the verdict is in `verification`.

Because the certificate is in the JSON output, a result can be checked again later, or by someone who did not run it, without the algorithm. `graph verify` reads the graph and a saved result, rebuilds the answer from its `certificate` and checks it with the same checkers, ignoring the `verification` the result carries:

```bash
graph run shortest-path --input route-map.dot --source A --target F --verify --json > path.json
graph verify --input route-map.dot --payload path.json
```

```text
verifiedCommand: run shortest-path
verification: valid (optimal)
```

It checks the results of every command above except `isomorphism` and `assignment`, whose inputs are not one graph. [The graph command](https://co-creative.github.io/netgraph/CLI.md#checking-an-answer) shows a result that fails it.

## Seeing a result on the graph

A verdict is quickest to check on the graph itself. `graph view --overlay` draws a JSON result over its graph, with the verdict as a badge such as "verified: optimal", or with the violations listed and their vertices and edges drawn in red. `--view` on the `run` command does both steps at once:

```bash
graph run shortest-path --input route-map.dot --source A --target F --verify --json > path.json
graph view route-map.dot --overlay path.json
graph run max-flow --input flow-network.dot --source Warehouse --target Store --verify --view
```

The second line opens the path A, B, D, E, F with the distance from A next to each vertex. The third opens the minimum cut of the flow network, the edges `A -> Store` and `B -> Store`, with the source side and the sink side in two colors. [Checking a result visually](https://co-creative.github.io/netgraph/VISUALIZATION.md#checking-a-result-visually) lists the commands that have a picture.

## See also

- [Shortest paths](SHORTEST_PATHS.md), [Structure](STRUCTURE_ANALYSIS.md), [Matching and coloring](https://co-creative.github.io/netgraph/MATCHING_AND_COLORING.md), [Maximum flow and minimum cut](https://co-creative.github.io/netgraph/MAX_FLOW_MIN_CUT.md), [Minimum spanning trees](https://co-creative.github.io/netgraph/MINIMUM_SPANNING_TREES.md), [Assignment](https://co-creative.github.io/netgraph/ASSIGNMENT.md) and [Isomorphism](https://co-creative.github.io/netgraph/ISOMORPHISM.md), the algorithms behind each certificate
- [The graph command](https://co-creative.github.io/netgraph/CLI.md#json-output), for the JavaScript Object Notation (JSON) output and its schemas
