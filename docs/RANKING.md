# Ranking

These methods score every vertex by how important it is. PageRank rewards vertices that important vertices point to, as search engines rank web pages. Closeness centrality rewards vertices near everything else, and betweenness centrality rewards vertices that many shortest routes pass through. All three work on directed and undirected graphs.

```csharp
using Net.Code.Graph;

var links = Graph.CreateDirected<string>(
    [("Home", "Products"), ("Home", "Blog"), ("Blog", "Products"), ("Products", "Checkout"), ("Checkout", "Home")]);

var rank = links.PageRank();
Console.WriteLine(string.Join(", ", rank.Scores.OrderByDescending(pair => pair.Value).Select(pair => pair.Key))); // Products, Checkout, Home, Blog

var centrality = links.CentralityMetrics();
Console.WriteLine(centrality.GetBetweenness("Products")); // 3
```

## Methods

| Method | Returns |
|---|---|
| `PageRank(options)` | `PageRankResult<TVertex>`: `Scores`, `GetScore(vertex)`, `IterationCount`, `Converged`. |
| `CentralityMetrics()` | `CentralityMetricsResult<TVertex>`: `Closeness`, `Betweenness`, `GetCloseness(vertex)`, `GetBetweenness(vertex)`. |

`options` is an optional `PageRankOptions<TVertex>` with `DampingFactor` (default 0.85), `MaxIterations` (default 1000) and `Tolerance` (default 10⁻⁸).

## PageRank

PageRank imagines a visitor who follows a random outgoing edge with probability `DampingFactor`, and otherwise jumps to a random vertex. A vertex's score is the share of time the visitor spends there. The scores add up to 1. A vertex without outgoing edges passes its score evenly to all vertices, so dead ends do not leak score. In an undirected graph, every edge can be followed both ways.

The method repeats the update until the scores change by at most `Tolerance` in total, or until `MaxIterations` rounds have run. `Converged` says which happened, and `IterationCount` how many rounds were used. `DampingFactor` must lie between 0 and 1, `MaxIterations` must be positive, and `Tolerance` must be positive and finite; otherwise the method throws `ArgumentOutOfRangeException` on `options`, also on an empty graph. An empty graph gives no scores.

## Centrality

Both centralities count edges, not weights.

Closeness says how near a vertex is to the others. For a vertex that reaches `r` of the other `n − 1` vertices at a total distance `d`, closeness is `(r / (n − 1)) · (r / d)`: the inverse of the average distance, scaled down when the vertex cannot reach everything. A vertex that reaches no other vertex has closeness 0. On a directed graph, distances follow the arrows.

Betweenness says how many shortest routes pass through a vertex. For every pair of other vertices, the vertex gets the share of their shortest paths that run through it. The values are not normalized: in a path `A – B – C`, `B` has betweenness 1. On an undirected graph each pair counts once.

## Cancellation and parallel work

Both methods take an optional `CancellationToken` as their last argument. PageRank checks it before every iteration and the centralities before every batch of searches; a canceled call throws `OperationCanceledException`.

On a machine with more than one processor, the centralities run their searches in parallel from 128 vertices, and PageRank splits every iteration over the processors from 40,000 vertices and edges together. The sizes come from the measurements in [Performance](PERFORMANCE.md#parallel-algorithms). Every sum is formed from the same terms in the same order as on one processor, so the scores are the same to the last bit, whatever the number of processors.

## Complexity

| Method | Time | Memory |
|---|---|---|
| `PageRank` | `O((V + E) · k)` for `k` iterations | `O(V + E)` |
| `CentralityMetrics` | `O(V · (V + E))`, Brandes' algorithm | `O(V + E)` per thread, plus one row of `V` values per source in a parallel batch |

## See also

- [Measurements](MEASUREMENTS.md) for degrees, eccentricity and connectivity
- [Graph theory: advanced concepts](graph-theory/beyond-the-basics.md)
