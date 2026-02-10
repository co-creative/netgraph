# Cut Vertices, Bridges, and Matching

This chapter covers three high-value theory topics often referenced with connectivity analysis.

1. Cut vertex (articulation point): removing it increases connected components.
2. Bridge (cut edge): removing it increases connected components.
3. Matching: a set of edges with no shared endpoint.

Reference graph:
[`dot/cut-vertex-bridge.dot`](dot/cut-vertex-bridge.dot)

## Brute-Force Cut Vertex and Bridge Checks in Code

`Net.Code.Graph` currently does not expose dedicated cut-vertex/bridge APIs, but you can derive them using weak components and repeated reconstruction.

```csharp
using Net.Code.Graph;
using Net.Code.Graph.Structures;

readonly record struct UndirectedPair(string U, string V)
{
    public UndirectedPair Normalize() =>
        string.CompareOrdinal(U, V) <= 0 ? this : new UndirectedPair(V, U);
}

var pairs = new[]
{
    new UndirectedPair("A", "B"),
    new UndirectedPair("B", "C"),
    new UndirectedPair("C", "D"),
    new UndirectedPair("C", "E"),
    new UndirectedPair("E", "F")
};

static DirectedAdjacencyGraph<string, Edge<string>> BuildAsBidirectional(IEnumerable<UndirectedPair> edges)
{
    var graph = Graph.CreateDirected<string>();
    foreach (var edge in edges)
    {
        graph.AddEdge(new Edge<string>(edge.U, edge.V));
        graph.AddEdge(new Edge<string>(edge.V, edge.U));
    }

    return graph;
}

var baseline = BuildAsBidirectional(pairs)
    .Algorithms()
    .Structure()
    .WeaklyConnectedComponents()
    .ComponentCount;

var articulationVertices = pairs
    .SelectMany(pair => new[] { pair.U, pair.V })
    .Distinct(StringComparer.Ordinal)
    .Where(candidate =>
    {
        var remainingEdges = pairs.Where(e => e.U != candidate && e.V != candidate);
        var components = BuildAsBidirectional(remainingEdges)
            .Algorithms()
            .Structure()
            .WeaklyConnectedComponents()
            .ComponentCount;
        return components > baseline;
    })
    .ToArray();

var bridges = pairs
    .Select(pair => pair.Normalize())
    .Distinct()
    .Where(candidate =>
    {
        var remainingEdges = pairs.Where(e => e.Normalize() != candidate);
        var components = BuildAsBidirectional(remainingEdges)
            .Algorithms()
            .Structure()
            .WeaklyConnectedComponents()
            .ComponentCount;
        return components > baseline;
    })
    .ToArray();
```

This approach is not optimal for very large graphs, but it is clear and easy to test.

## Matching Concept with a Bipartite Graph

Use [`dot/matching-bipartite.dot`](dot/matching-bipartite.dot).

Example of simple greedy matching logic:

```csharp
var edges = new (string Left, string Right)[]
{
    ("U1", "V1"),
    ("U1", "V2"),
    ("U2", "V2"),
    ("U2", "V3"),
    ("U3", "V1")
};

var matchedRight = new HashSet<string>(StringComparer.Ordinal);
var matching = new List<(string Left, string Right)>();
foreach (var left in edges.Select(e => e.Left).Distinct(StringComparer.Ordinal))
{
    var candidate = edges.FirstOrDefault(e => e.Left == left && !matchedRight.Contains(e.Right));
    if (candidate != default)
    {
        matching.Add(candidate);
        matchedRight.Add(candidate.Right);
    }
}
```

## CLI Illustration

```bash
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run cut-vertices --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run bridges --input docs/graph-theory/dot/cut-vertex-bridge.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- run maximal-matching --input docs/graph-theory/dot/matching-bipartite.dot --json
dotnet run --project src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -- render --input docs/graph-theory/dot/matching-bipartite.dot --format svg --output docs/graph-theory/dot/matching-bipartite.svg
```

Current note:

1. These capabilities are available in the CLI.
2. Equivalent first-class core-library APIs are roadmap items in `docs/POST_MVP_PLAN.md` and `docs/IMPLEMENTATION_CHECKLIST.json`.

## Practice

1. Add an extra edge in `matching-bipartite.dot` that enables a larger matching.
2. Re-run your greedy matcher and compare cardinality.
3. Validate visually by rendering to SVG.

Previous: [Graph Measurements and Connectivity](09-graph-measurements-and-connectivity.md)  
Back to overview: [Graph Theory Introduction](README.md)
