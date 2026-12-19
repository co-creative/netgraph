# Communities

These methods split the vertices of an undirected graph into communities: groups whose vertices are more connected to each other than to the rest of the graph. Friend circles in a social network, modules in a software dependency graph and clusters of related documents are typical communities. The library offers the Leiden algorithm, the Louvain method and label propagation, and measures the result with modularity.

```csharp
using Net.Code.Graph;

var friends = Graph.CreateUndirected<string>(
[
    ("Ann", "Ben"), ("Ann", "Cat"), ("Ben", "Cat"), ("Ben", "Dan"), ("Cat", "Dan"),
    ("Dan", "Eve"),
    ("Eve", "Fay"), ("Eve", "Gus"), ("Fay", "Gus"), ("Fay", "Hal"), ("Gus", "Hal"),
]);

var groups = friends.Leiden();
Console.WriteLine(string.Join(" | ", groups.Communities.Select(community => string.Join(", ", community)))); // Ann, Ben, Cat, Dan | Eve, Fay, Gus, Hal
Console.WriteLine(groups.Modularity.ToString("0.000")); // 0.409
Console.WriteLine(groups.CommunityOf("Eve")); // 1
```

The same graph in the interactive view, colored by community:

```dot live view=communities height=360
graph Friends {
  Ann -- Ben; Ann -- Cat; Ben -- Cat; Ben -- Dan; Cat -- Dan;
  Dan -- Eve;
  Eve -- Fay; Eve -- Gus; Fay -- Gus; Fay -- Hal; Gus -- Hal;
}
```

## Methods

| Method | Returns |
|---|---|
| `Leiden(resolution, theta, seed, cancellationToken)` | `CommunityResult<TVertex>`; every community is connected. |
| `Louvain(resolution, seed, cancellationToken)` | `CommunityResult<TVertex>`. |
| `LabelPropagation(seed, maxIterations, cancellationToken)` | `CommunityResult<TVertex>`. |
| `Modularity(communities, resolution)` | The modularity of a partition you give, as a `double`. |
| `Modularity(communityOf, resolution)` | The same, for a function that gives each vertex a community label. |

Every method has an overload that takes a weight selector, `Func<TEdge, double>`: right after the graph for the detection methods, such as `Louvain(edge => edge.Weight)`, and after the partition for `Modularity`, such as `Modularity(communities, edge => edge.Weight)`. All parameters after it are optional: `resolution` defaults to 1, `theta` to 0.01, `seed` to none and `maxIterations` to 100. The methods are also available as `graph.Algorithms().Communities()`.

`CommunityResult<TVertex>` holds `Communities`, a list of vertex lists, `Count`, `Modularity`, `CommunityOf(vertex)`, which throws `KeyNotFoundException` for a vertex that is not in the graph, and `TryGetCommunityOf(vertex, out community)`. Communities are numbered by their first vertex in insertion order, and list their vertices in insertion order, so the first vertex of the graph is always in community 0.

## Modularity

Modularity scores a partition by comparing the edge weight inside each community with the weight a random graph with the same vertex degrees would put there. A score near 0 means the communities are no better than chance, and real networks with clear groups score between about 0.3 and 0.7. Putting every vertex in one community always scores 0. Community detection is the search for a partition with a high score; finding the highest is too expensive for large graphs, so the algorithms find a very good one instead.

The library computes modularity as NetworkX does. With `m` the total edge weight, `L_c` the weight of the edges inside community `c` and `K_c` the sum of the degrees of its vertices, the score is the sum over all communities of `L_c / m − γ · (K_c / 2m)²`, where `γ` is the resolution. A self-loop counts once in `m` and in `L_c`, and twice in the degree of its vertex, as in the degree sum formula. A graph without edges, or whose edges all weigh 0, has modularity 0. In the example, both groups hold 5 of the 11 edges and have a degree sum of 11, so the score is `2 · (5/11 − (11/22)²) = 0.409`.

`Modularity(communities)` checks that the communities form a partition: every vertex of the graph must be in exactly one of them. A vertex that is missing, that appears twice or that is not in the graph throws `ArgumentException`. Empty communities are allowed and add nothing. `CommunityResult.Modularity` is the score at the resolution the algorithm ran with, so it equals `Modularity(result.Communities, resolution)`; label propagation does not use a resolution and reports the score at 1.

```csharp
using Net.Code.Graph;

var friends = Graph.CreateUndirected<string>(
[
    ("Ann", "Ben"), ("Ann", "Cat"), ("Ben", "Cat"), ("Ben", "Dan"), ("Cat", "Dan"),
    ("Dan", "Eve"),
    ("Eve", "Fay"), ("Eve", "Gus"), ("Fay", "Gus"), ("Fay", "Hal"), ("Gus", "Hal"),
]);

Console.WriteLine(friends.Modularity([["Ann", "Ben", "Cat"], ["Dan", "Eve"], ["Fay", "Gus", "Hal"]]).ToString("0.000")); // 0.298
Console.WriteLine(friends.Modularity(vertex => vertex is "Ann" or "Ben" or "Cat" or "Dan" ? 0 : 1).ToString("0.000")); // 0.409
Console.WriteLine(friends.Modularity([friends.Vertices])); // 0
```

## The resolution

Modularity on its own has a resolution limit: in a large graph, two small groups joined by a single edge can score higher together than apart, so they are merged although they are clearly separate. The resolution `γ` moves that limit. Above 1, it favors more and smaller communities; below 1, fewer and larger ones; at 0, every connected component becomes one community. The resolution must be finite and not negative; otherwise the methods throw `ArgumentOutOfRangeException`. There is no single right value: try a few and keep the communities that make sense for the data.

## Leiden, Louvain and label propagation

The Louvain method (Blondel and others, 2008) starts with every vertex in a community of its own. It moves vertices one at a time to the neighboring community that raises modularity most, until no move helps, and then merges every community into a single vertex and repeats on that smaller graph, until nothing changes. It is fast and finds good partitions, but it can return a community whose vertices are not connected to each other: a vertex that held a community together can move away later, and the rest of the community stays behind.

The Leiden algorithm (Traag, Waltman and van Eck, 2019) fixes that. It moves vertices as Louvain does, but before it merges a community into one vertex, it refines it: inside each community it starts again from single vertices and merges only vertices and sub-communities that are well connected to the rest of the community. The merged graph is built from these refined sub-communities, so a badly connected part is never frozen into a community. Every community that `Leiden` returns is connected, and its modularity is usually as high as Louvain's or higher. The refinement picks among the merges that do not lower modularity at random, including the choice to stay alone, with a probability proportional to `exp(ΔQ / θ)`, where ΔQ is the gain in modularity. `theta` sets how random that choice is: the smaller it is compared with the gains, the more often the best merge wins. Gains in modularity shrink as a graph grows, so on a large graph the default of 0.01 makes the choice nearly uniform among the acceptable merges, which is what lets the refinement explore. `theta` must be positive and finite.

Label propagation (Raghavan, Albert and Kumara, 2007) gives every vertex its own label and then lets each vertex in turn take the label that carries the most edge weight among its neighbors, until no label changes or `maxIterations` rounds have run; a vertex keeps its own label when it is among the best. It does not optimize modularity and is the fastest of the three, but its result is coarser, and on a small, tightly linked graph one label can spread to every vertex. Prefer Leiden unless the graph is very large and a rough answer is enough.

## Seeds and repeatable results

Without a seed, every method visits the vertices in insertion order and returns the same partition every time. With a seed, the methods visit the vertices in an order shuffled by that seed, and label propagation breaks ties between equally strong labels at random; the same seed always gives the same partition. Leiden's refinement step is random in both cases: it uses the seed when one is given, and a fixed internal seed otherwise. Running with a few seeds and keeping the result with the highest modularity is a cheap way to get closer to the best partition.

## Weights

With a weight selector, an edge counts with its weight instead of 1, both in the modularity score and in the moves. Weights must be finite and not negative; otherwise the method throws `ArgumentOutOfRangeException` on `weight`. An edge of weight 0 counts as no edge for modularity, so it never pulls two vertices into one community.

```csharp
using Net.Code.Graph;

var calls = Graph.CreateUndirected<string, Call>(
[
    new("Ann", "Ben", 30), new("Ben", "Cat", 2), new("Cat", "Dan", 45), new("Dan", "Ann", 1),
]);

var teams = calls.Louvain(call => call.Minutes);
Console.WriteLine(string.Join(" | ", teams.Communities.Select(team => string.Join(", ", team)))); // Ann, Ben | Cat, Dan

record Call(string Source, string Target, double Minutes) : IEdge<string>;
```

## Cancellation

The three detection methods take an optional `CancellationToken` as their last parameter and check it between rounds, so a long run on a large graph can be stopped; they then throw `OperationCanceledException`. `Modularity` runs in linear time and takes no token.

## Command line

`graph run communities` runs the same algorithms on a GraphML, DOT, GML or JSON Graph Format file, or an edge list. A directed file is read as undirected.

```bash
graph run communities --input social-network.dot
graph run communities --input network.graphml --algorithm leiden --resolution 1.5 --seed 7 --weight-key strength --json
```

`--algorithm` is `louvain` (the default), `leiden` or `label-propagation`. `--weight-key` names the edge attribute that holds the weight; without it, the command uses `weight` when every edge has a number for it, as `graph view` and the playground do, and otherwise every edge weighs 1. The answer lists the communities, each sorted by vertex name, and the modularity. [The graph tool](GRAPH_CLI.md) lists all options, and `graph view` has a Communities view that colors the vertices by their Louvain community.

## Complexity

| Method | Time | Memory |
|---|---|---|
| `Louvain`, `Leiden` | `O(V + E)` per round of moves; a run needs a few rounds on each of a few levels, so it is close to linear in practice | `O(V + E)` |
| `LabelPropagation` | `O((V + E) · k)` for `k` rounds | `O(V + E)` |
| `Modularity` | `O(V + E)` | `O(V + E)` |

## See also

- [Structure](STRUCTURE_ANALYSIS.md) for connected components, which split a graph where it falls apart rather than where it is thin
- [Ranking](RANKING.md) for the most important vertices of each community
- [Typical graph problems](PROBLEMS.md)
