namespace Net.Code.Graph;

/// <summary>
/// Builds standard graphs: paths, cycles, complete graphs, stars, grids, trees, and random graphs after the
/// Erdős–Rényi, Barabási–Albert and Watts–Strogatz models.
/// </summary>
/// <remarks>
/// Every generator numbers its vertices <c>0</c> to <c>n − 1</c>, adds them in that order, including vertices
/// without edges, and joins them with <see cref="Edge{TVertex}"/> edges. The graphs are simple: they have no
/// self-loops and no parallel edges. The random generators take an optional seed; with a seed, the graph is the
/// same on every run and every machine, and without one it differs from call to call.
/// </remarks>
public static partial class GraphGenerators
{
    /// <summary>
    /// Creates the path graph: vertices <c>0</c> to <c>vertexCount − 1</c> in a line, each joined to the next.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 0 or more.</param>
    /// <returns>An undirected graph with <c>vertexCount − 1</c> edges, or none when it has fewer than two vertices.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="vertexCount"/> is negative.</exception>
    /// <remarks>Takes <c>O(n)</c> time.</remarks>
    public static UndirectedGraph<int, Edge<int>> Path(int vertexCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCount);
        var graph = CreateUndirected(vertexCount, Math.Max(vertexCount - 1, 0));
        for (var vertex = 1; vertex < vertexCount; vertex++)
        {
            graph.AddEdge(new Edge<int>(vertex - 1, vertex));
        }

        return graph;
    }

    /// <summary>
    /// Creates the directed path graph: vertices <c>0</c> to <c>vertexCount − 1</c> in a line, each with an edge to the next.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 0 or more.</param>
    /// <returns>A directed graph with <c>vertexCount − 1</c> edges, or none when it has fewer than two vertices.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="vertexCount"/> is negative.</exception>
    /// <remarks>Takes <c>O(n)</c> time.</remarks>
    public static DirectedAdjacencyGraph<int, Edge<int>> DirectedPath(int vertexCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCount);
        var graph = CreateDirected(vertexCount, Math.Max(vertexCount - 1, 0));
        for (var vertex = 1; vertex < vertexCount; vertex++)
        {
            graph.AddEdge(new Edge<int>(vertex - 1, vertex));
        }

        return graph;
    }

    /// <summary>
    /// Creates the cycle graph: a path from <c>0</c> to <c>vertexCount − 1</c> closed by an edge back to <c>0</c>.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 3 or more, the smallest cycle without parallel edges.</param>
    /// <returns>An undirected graph with <paramref name="vertexCount"/> edges, in which every vertex has degree 2.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="vertexCount"/> is less than 3.</exception>
    /// <remarks>Takes <c>O(n)</c> time.</remarks>
    public static UndirectedGraph<int, Edge<int>> Cycle(int vertexCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(vertexCount, 3);
        var graph = CreateUndirected(vertexCount, vertexCount);
        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            graph.AddEdge(new Edge<int>(vertex, (vertex + 1) % vertexCount));
        }

        return graph;
    }

    /// <summary>
    /// Creates the directed cycle graph: an edge from every vertex <c>i</c> to <c>i + 1</c>, and from the last vertex back to <c>0</c>.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 2 or more, the smallest cycle without a self-loop.</param>
    /// <returns>A directed graph with <paramref name="vertexCount"/> edges, in which every vertex has in-degree and out-degree 1.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="vertexCount"/> is less than 2.</exception>
    /// <remarks>Takes <c>O(n)</c> time.</remarks>
    public static DirectedAdjacencyGraph<int, Edge<int>> DirectedCycle(int vertexCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(vertexCount, 2);
        var graph = CreateDirected(vertexCount, vertexCount);
        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            graph.AddEdge(new Edge<int>(vertex, (vertex + 1) % vertexCount));
        }

        return graph;
    }

    /// <summary>
    /// Creates the complete graph: every pair of distinct vertices is joined by an edge.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 0 or more.</param>
    /// <returns>An undirected graph with <c>n(n − 1)/2</c> edges, each from the lower to the higher vertex.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="vertexCount"/> is negative, or the graph would have more edges than an array can hold.
    /// </exception>
    /// <remarks>Takes <c>O(n²)</c> time.</remarks>
    public static UndirectedGraph<int, Edge<int>> Complete(int vertexCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCount);
        var graph = CreateUndirected(vertexCount, ArraySize((long)vertexCount * (vertexCount - 1) / 2, nameof(vertexCount)));
        for (var source = 0; source < vertexCount; source++)
        {
            for (var target = source + 1; target < vertexCount; target++)
            {
                graph.AddEdge(new Edge<int>(source, target));
            }
        }

        return graph;
    }

    /// <summary>
    /// Creates the star graph: vertex <c>0</c> is the center, joined to each of the other vertices.
    /// </summary>
    /// <param name="vertexCount">The number of vertices, the center included; 0 or more.</param>
    /// <returns>An undirected graph with <c>vertexCount − 1</c> edges, or none when it has fewer than two vertices.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="vertexCount"/> is negative.</exception>
    /// <remarks>Takes <c>O(n)</c> time.</remarks>
    public static UndirectedGraph<int, Edge<int>> Star(int vertexCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCount);
        var graph = CreateUndirected(vertexCount, Math.Max(vertexCount - 1, 0));
        for (var leaf = 1; leaf < vertexCount; leaf++)
        {
            graph.AddEdge(new Edge<int>(0, leaf));
        }

        return graph;
    }

    /// <summary>
    /// Creates the grid graph: <paramref name="rows"/> by <paramref name="columns"/> vertices, each joined to its
    /// neighbors to the right and below.
    /// </summary>
    /// <param name="rows">The number of rows; 0 or more.</param>
    /// <param name="columns">The number of columns; 0 or more.</param>
    /// <returns>
    /// An undirected graph in which the vertex in row <c>r</c> and column <c>c</c> is <c>r · columns + c</c>. It has
    /// <c>rows(columns − 1) + columns(rows − 1)</c> edges; corner vertices have degree 2 and inner vertices degree 4.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="rows"/> or <paramref name="columns"/> is negative, or the grid would have more vertices than an array can hold.
    /// </exception>
    /// <remarks>Takes <c>O(rows · columns)</c> time.</remarks>
    public static UndirectedGraph<int, Edge<int>> Grid(int rows, int columns)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(columns);
        var vertexCount = ArraySize((long)rows * columns, nameof(rows));
        var edgeCount = rows == 0 || columns == 0 ? 0 : ArraySize((2L * rows * columns) - rows - columns, nameof(rows));
        var graph = CreateUndirected(vertexCount, edgeCount);
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var vertex = (row * columns) + column;
                if (column + 1 < columns)
                {
                    graph.AddEdge(new Edge<int>(vertex, vertex + 1));
                }

                if (row + 1 < rows)
                {
                    graph.AddEdge(new Edge<int>(vertex, vertex + columns));
                }
            }
        }

        return graph;
    }

    /// <summary>
    /// Creates the complete bipartite graph: every vertex on the left is joined to every vertex on the right, and
    /// no two vertices on the same side are joined.
    /// </summary>
    /// <param name="leftCount">The number of vertices on the left, numbered <c>0</c> to <c>leftCount − 1</c>; 0 or more.</param>
    /// <param name="rightCount">The number of vertices on the right, numbered from <paramref name="leftCount"/> on; 0 or more.</param>
    /// <returns>An undirected graph with <c>leftCount · rightCount</c> edges, each from the left vertex to the right one.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="leftCount"/> or <paramref name="rightCount"/> is negative, or the graph would have more
    /// vertices or edges than an array can hold.
    /// </exception>
    /// <remarks>Takes <c>O(leftCount · rightCount)</c> time.</remarks>
    public static UndirectedGraph<int, Edge<int>> CompleteBipartite(int leftCount, int rightCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(leftCount);
        ArgumentOutOfRangeException.ThrowIfNegative(rightCount);
        var vertexCount = ArraySize((long)leftCount + rightCount, nameof(rightCount));
        var graph = CreateUndirected(vertexCount, ArraySize((long)leftCount * rightCount, nameof(rightCount)));
        for (var left = 0; left < leftCount; left++)
        {
            for (var right = leftCount; right < vertexCount; right++)
            {
                graph.AddEdge(new Edge<int>(left, right));
            }
        }

        return graph;
    }

    /// <summary>
    /// Creates the balanced tree: a root, vertex <c>0</c>, whose every vertex above the last level has
    /// <paramref name="branchingFactor"/> children.
    /// </summary>
    /// <param name="branchingFactor">The number of children of every vertex that is not a leaf; 1 or more.</param>
    /// <param name="height">The number of edges from the root to every leaf; 0 or more.</param>
    /// <returns>
    /// An undirected tree in which the children of vertex <c>i</c> are <c>i · branchingFactor + 1</c> to
    /// <c>i · branchingFactor + branchingFactor</c>, numbered level by level. Each edge goes from parent to child.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="branchingFactor"/> is less than 1, <paramref name="height"/> is negative, or the tree would
    /// have more vertices than an array can hold.
    /// </exception>
    /// <remarks>Takes <c>O(n)</c> time for the <c>n</c> vertices of the tree.</remarks>
    public static UndirectedGraph<int, Edge<int>> BalancedTree(int branchingFactor, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(branchingFactor, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(height);

        long vertexCount = 1;
        long levelSize = 1;
        for (var level = 1; level <= height; level++)
        {
            levelSize *= branchingFactor;
            vertexCount += levelSize;
            if (vertexCount > Array.MaxLength)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "The tree would have more vertices than an array can hold.");
            }
        }

        var graph = CreateUndirected((int)vertexCount, (int)vertexCount - 1);
        for (var child = 1; child < vertexCount; child++)
        {
            graph.AddEdge(new Edge<int>((child - 1) / branchingFactor, child));
        }

        return graph;
    }

    private static UndirectedGraph<int, Edge<int>> CreateUndirected(int vertexCount, int edgeCount)
    {
        var graph = new UndirectedGraph<int, Edge<int>>(vertexCount, edgeCount);
        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            graph.AddVertex(vertex);
        }

        return graph;
    }

    private static DirectedAdjacencyGraph<int, Edge<int>> CreateDirected(int vertexCount, int edgeCount)
    {
        var graph = new DirectedAdjacencyGraph<int, Edge<int>>(vertexCount, edgeCount);
        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            graph.AddVertex(vertex);
        }

        return graph;
    }

    /// <summary>Checks that <paramref name="count"/> vertices or edges fit in an array.</summary>
    private static int ArraySize(long count, string paramName) =>
        count <= Array.MaxLength
            ? (int)count
            : throw new ArgumentOutOfRangeException(paramName, "The graph would have more vertices or edges than an array can hold.");
}
