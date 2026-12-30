<!-- Generated from docs/IMPLICIT_SEARCH.md by: dotnet run --project src/Net.Code.Graph.Site -- docs --skill plugins/netgraph/skills/netgraph/SKILL.md. Do not edit. -->

# Implicit search

`Search` finds paths in a graph that is never built. You give it a start node and a function that lists a node's neighbors, and it generates only the nodes it visits. Use it for puzzles, grids and other state spaces, for graphs too large to store, and when building a graph would cost more than the one query you need.

`Search.BreadthFirst` runs a breadth-first search (BFS) for steps without costs, `Search.Dijkstra` handles non-negative step costs, and `Search.AStar` runs A* (A-star) when a lower bound on the remaining cost is known. All three are in the `Net.Code.Graph` namespace.

## A first search

A node can be any type with value equality: an `int`, a tuple, a `record struct` or a class with a comparer. This maze search uses `(X, Y)` tuples. It returns the shortest route from `S` to `E` in steps:

```csharp
using Net.Code.Graph;

string[] maze =
[
    "S.#.....",
    ".##.###.",
    "....#...",
    ".##...#E",
];

IEnumerable<(int X, int Y)> Moves((int X, int Y) p)
{
    foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (-1, 0), (0, -1) })
    {
        var (x, y) = (p.X + dx, p.Y + dy);
        if (y >= 0 && y < maze.Length && x >= 0 && x < maze[y].Length && maze[y][x] != '#')
        {
            yield return (x, y);
        }
    }
}

var result = Search.BreadthFirst((0, 0), Moves, p => p == (7, 3));

if (result.Found)
{
    Console.WriteLine(result.Cost);       // 12
    Console.WriteLine(result.Path.Count); // 13
}
```

The exit is 12 steps away, and the path lists 13 cells because it includes both the start and the exit.

The target is a predicate, so "any exit", "any state where the puzzle is solved" or "the first node with property X" work the same way as one fixed node. Without a predicate the search explores everything reachable, and the result answers `CostTo(node)`, `PathTo(node)` and `Reached(node)` for every node it found.

## Weighted steps and A*

`Search.Dijkstra` takes neighbors as `(Node, Cost)` pairs. The cost type comes from those pairs, as with the graph algorithms: `int`, `long`, `double`, `decimal` and any other `INumber<T>` value type work. `Search.AStar` adds a heuristic that must never overestimate the remaining cost. With a consistent heuristic the first path to reach the target is optimal.

```csharp fragment
var route = Search.AStar(
    start,
    node => RoadsFrom(node),               // IEnumerable<(City Node, int Cost)>
    isTarget: node => node == goal,
    heuristic: node => StraightLineKm(node, goal));
```

C# infers `TCost` from the type that the neighbor function returns. A lambda that returns a collection expression, such as `city => [("Brussels", 56)]`, has no return type of its own, because a collection expression only takes the type its target gives it. The compiler then cannot infer the type arguments and reports error CS0411. Name the type arguments, or give the lambda an explicit return type:

```csharp
using Net.Code.Graph;

var roads = new Dictionary<string, (string To, int Km)[]>
{
    ["Ghent"] = [("Brussels", 56), ("Antwerp", 60)],
    ["Antwerp"] = [("Brussels", 45)],
};

// Explicit type arguments: TNode is string, TCost is int.
var route = Search.Dijkstra<string, int>(
    "Ghent",
    city => roads.TryGetValue(city, out var next) ? [.. next] : [],
    isTarget: city => city == "Brussels");

// Or an explicit lambda return type; the type arguments are then inferred.
var same = Search.Dijkstra(
    "Ghent",
    IEnumerable<(string, int)> (city) => roads.TryGetValue(city, out var next) ? [.. next] : [],
    isTarget: city => city == "Brussels");

Console.WriteLine($"{route.Cost} and {same.Cost}"); // 56 and 56
```

Typing only the lambda parameter, as in `(string city) => [...]`, is not enough, because the return type is still unknown. A local function or method with a declared return type, like `Moves` above, and a lambda that returns an array with a type, such as `new[] { ("Brussels", 56) }`, infer without help.

Every step cost must be finite and non-negative; anything else throws `ArgumentOutOfRangeException`. Path costs are summed with checked arithmetic, so an overflow throws instead of giving a wrong answer.

## Faster neighbor functions

An `IEnumerable` neighbor function allocates an enumerator for every node it expands. For hot searches, write the neighbors into a span instead. The search lends you a buffer of `maxDegree` slots, and you return how many you filled:

```csharp
using Net.Code.Graph;

const int Side = 300;

int Neighbors(int cell, Span<(int Node, double Cost)> destination)
{
    int x = cell % Side, y = cell / Side, count = 0;
    if (x + 1 < Side) destination[count++] = (cell + 1, CostAt(x + 1, y));
    if (y + 1 < Side) destination[count++] = (cell + Side, CostAt(x, y + 1));
    if (x > 0) destination[count++] = (cell - 1, CostAt(x - 1, y));
    if (y > 0) destination[count++] = (cell - Side, CostAt(x, y - 1));
    return count;
}

var result = Search.Dijkstra<int, double>(0, Neighbors, maxDegree: 4, isTarget: cell => cell == Side * Side - 1);
Console.WriteLine(result.Path.Count); // 599

// The terrain: every cell costs between 1 and 3 to enter.
static double CostAt(int x, int y) => 1 + (x * 7 + y * 13) % 3;
```

Returning more than `maxDegree` items throws `InvalidOperationException`; the buffer is never silently truncated.

## Dense node indexes

By default the search tracks nodes in a hash table that uses `SearchOptions.Comparer`, or the default comparer. When every node maps to a small integer, such as a cell index or an enumeration of states, set `DenseIndex` and `DenseSize`. The search then stores its state in flat arrays indexed by that integer and never hashes:

```csharp fragment
var options = new SearchOptions<int> { DenseIndex = cell => cell, DenseSize = Side * Side };
var result = Search.Dijkstra<int, double>(0, Neighbors, maxDegree: 4, isTarget: cell => cell == Side * Side - 1, options: options);
```

An index outside `[0, DenseSize)` throws `ArgumentOutOfRangeException`. Dense mode allocates `DenseSize` slots up front, so use it only when the key space is not much larger than the part you expect to explore.

## Node representation

Search speed depends mainly on the cost of hashing and comparing the node type, and a class with several fields and a custom `Equals` is more expensive to hash than an integer. When a state fits in 64 bits, pack it into a `long` or a small `readonly record struct` of integers. For example, a sliding puzzle with 16 tiles of 4 bits each fits in one `ulong`. Pass a comparer through `SearchOptions.Comparer` only when the node type's own equality is not the identity you want.

## Choosing between `Search` and a graph

Build a `DirectedAdjacencyGraph` or `UndirectedGraph` when you query the same graph many times, need several algorithms on it, or need edge objects in the result. The graph caches its adjacency snapshot, so repeated queries pay nothing to rebuild it. Use `Search` when the graph is generated by rules, is too large to store, or is used for one query.

## See also

- [Shortest paths](SHORTEST_PATHS.md)
- [Complexity](https://co-creative.github.io/netgraph/COMPLEXITY.md)
- [Performance](https://co-creative.github.io/netgraph/PERFORMANCE.md)
