using System.Runtime.CompilerServices;

namespace Net.Code.Graph;

public static partial class GraphGenerators
{
    /// <summary>
    /// Creates a random graph after the Erdős–Rényi model <c>G(n, p)</c>: each pair of distinct vertices is joined
    /// by an edge with probability <paramref name="edgeProbability"/>, independently of the other pairs.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 0 or more.</param>
    /// <param name="edgeProbability">The probability of each edge, from 0 (no edges) to 1 (the complete graph).</param>
    /// <param name="seed">
    /// The seed of the random numbers. With a seed, the graph is the same on every run and every machine; without
    /// one, it differs from call to call.
    /// </param>
    /// <returns>
    /// An undirected graph with <c>p · n(n − 1)/2</c> edges on average. Each edge goes from the lower to the higher vertex.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="vertexCount"/> is negative, <paramref name="edgeProbability"/> is not between 0 and 1, or the
    /// expected number of edges is more than an array can hold.
    /// </exception>
    /// <remarks>
    /// Skips from one edge to the next with a geometric jump (Batagelj and Brandes, 2005), so it takes <c>O(n + m)</c>
    /// time for <c>m</c> edges, instead of the <c>O(n²)</c> of trying every pair.
    /// </remarks>
    public static UndirectedGraph<int, Edge<int>> ErdosRenyi(int vertexCount, double edgeProbability, int? seed = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCount);
        ThrowIfNotProbability(edgeProbability);

        var pairCount = (long)vertexCount * (vertexCount - 1) / 2;
        var graph = CreateUndirected(vertexCount, ExpectedEdges(pairCount, edgeProbability, nameof(vertexCount)));
        foreach (var (lower, higher) in SampleOrderedPairs(pairCount, edgeProbability, CreateRandom(seed)))
        {
            graph.AddEdge(new Edge<int>(lower, higher));
        }

        return graph;
    }

    /// <summary>
    /// Creates a random directed graph: each ordered pair of distinct vertices gets an edge with probability
    /// <paramref name="edgeProbability"/>, independently of the other pairs. The directed form of <see cref="ErdosRenyi"/>.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 0 or more.</param>
    /// <param name="edgeProbability">The probability of each edge, from 0 (no edges) to 1 (an edge each way between every two vertices).</param>
    /// <param name="seed">
    /// The seed of the random numbers. With a seed, the graph is the same on every run and every machine; without
    /// one, it differs from call to call.
    /// </param>
    /// <returns>A directed graph with <c>p · n(n − 1)</c> edges on average and no self-loops.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="vertexCount"/> is negative, <paramref name="edgeProbability"/> is not between 0 and 1, or the
    /// expected number of edges is more than an array can hold.
    /// </exception>
    /// <remarks>Skips from one edge to the next with a geometric jump, so it takes <c>O(n + m)</c> time for <c>m</c> edges.</remarks>
    public static DirectedAdjacencyGraph<int, Edge<int>> RandomDirected(int vertexCount, double edgeProbability, int? seed = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCount);
        ThrowIfNotProbability(edgeProbability);

        var pairCount = (long)vertexCount * (vertexCount - 1);
        var graph = CreateDirected(vertexCount, ExpectedEdges(pairCount, edgeProbability, nameof(vertexCount)));
        foreach (var index in SampleIndices(pairCount, edgeProbability, CreateRandom(seed)))
        {
            // Row "source" lists the vertexCount - 1 targets other than the source itself.
            var source = (int)(index / (vertexCount - 1));
            var target = (int)(index % (vertexCount - 1));
            graph.AddEdge(new Edge<int>(source, target >= source ? target + 1 : target));
        }

        return graph;
    }

    /// <summary>
    /// Creates a random directed acyclic graph (DAG): each pair of distinct vertices gets an edge from the lower to
    /// the higher vertex with probability <paramref name="edgeProbability"/>, independently of the other pairs.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 0 or more.</param>
    /// <param name="edgeProbability">The probability of each edge, from 0 (no edges) to 1 (every forward edge).</param>
    /// <param name="seed">
    /// The seed of the random numbers. With a seed, the graph is the same on every run and every machine; without
    /// one, it differs from call to call.
    /// </param>
    /// <returns>
    /// A directed graph with <c>p · n(n − 1)/2</c> edges on average. Every edge goes from a lower to a higher vertex,
    /// so <c>0, 1, …, n − 1</c> is a topological order.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="vertexCount"/> is negative, <paramref name="edgeProbability"/> is not between 0 and 1, or the
    /// expected number of edges is more than an array can hold.
    /// </exception>
    /// <remarks>Skips from one edge to the next with a geometric jump, so it takes <c>O(n + m)</c> time for <c>m</c> edges.</remarks>
    public static DirectedAdjacencyGraph<int, Edge<int>> RandomDag(int vertexCount, double edgeProbability, int? seed = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCount);
        ThrowIfNotProbability(edgeProbability);

        var pairCount = (long)vertexCount * (vertexCount - 1) / 2;
        var graph = CreateDirected(vertexCount, ExpectedEdges(pairCount, edgeProbability, nameof(vertexCount)));
        foreach (var (lower, higher) in SampleOrderedPairs(pairCount, edgeProbability, CreateRandom(seed)))
        {
            graph.AddEdge(new Edge<int>(lower, higher));
        }

        return graph;
    }

    /// <summary>
    /// Creates a random scale-free graph after the Barabási–Albert model: each new vertex joins
    /// <paramref name="edgesPerVertex"/> existing vertices, chosen with a probability proportional to their degree.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; more than <paramref name="edgesPerVertex"/>.</param>
    /// <param name="edgesPerVertex">The number of edges each new vertex brings, <c>m</c>; 1 or more.</param>
    /// <param name="seed">
    /// The seed of the random numbers. With a seed, the graph is the same on every run and every machine; without
    /// one, it differs from call to call.
    /// </param>
    /// <returns>
    /// An undirected graph with exactly <c>m(n − m)</c> edges. It starts as a star with center <c>0</c> and leaves
    /// <c>1</c> to <c>m</c>; every later vertex <c>v</c> then gets edges from <c>v</c> to <c>m</c> distinct earlier vertices.
    /// The graph is connected, and a few early vertices collect most of the edges.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="edgesPerVertex"/> is less than 1, <paramref name="vertexCount"/> is not greater than
    /// <paramref name="edgesPerVertex"/>, or the graph would have more edges than an array can hold.
    /// </exception>
    /// <remarks>Takes <c>O(n · m)</c> time on average.</remarks>
    public static UndirectedGraph<int, Edge<int>> BarabasiAlbert(int vertexCount, int edgesPerVertex, int? seed = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(edgesPerVertex, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(vertexCount, edgesPerVertex);

        var edgeCount = ArraySize((long)edgesPerVertex * (vertexCount - edgesPerVertex), nameof(vertexCount));
        var endpoints = new int[ArraySize(2L * edgeCount, nameof(vertexCount))];
        var graph = CreateUndirected(vertexCount, edgeCount);
        var random = CreateRandom(seed);

        // Every vertex appears in endpoints once per edge that touches it, so a uniform pick from endpoints is a
        // pick proportional to degree.
        var endpointCount = 0;
        for (var leaf = 1; leaf <= edgesPerVertex; leaf++)
        {
            graph.AddEdge(new Edge<int>(0, leaf));
            endpoints[endpointCount++] = 0;
            endpoints[endpointCount++] = leaf;
        }

        var targets = new int[edgesPerVertex];
        var chosenBy = new int[vertexCount];
        for (var vertex = edgesPerVertex + 1; vertex < vertexCount; vertex++)
        {
            var targetCount = 0;
            while (targetCount < edgesPerVertex)
            {
                var target = endpoints[random.Next(endpointCount)];
                if (chosenBy[target] != vertex)
                {
                    chosenBy[target] = vertex;
                    targets[targetCount++] = target;
                }
            }

            foreach (var target in targets)
            {
                graph.AddEdge(new Edge<int>(vertex, target));
                endpoints[endpointCount++] = target;
                endpoints[endpointCount++] = vertex;
            }
        }

        return graph;
    }

    /// <summary>
    /// Creates a random small-world graph after the Watts–Strogatz model: a ring in which every vertex is joined to
    /// its <paramref name="nearestNeighbors"/> nearest vertices, after which each edge is moved to a random new end
    /// with probability <paramref name="rewiringProbability"/>.
    /// </summary>
    /// <param name="vertexCount">The number of vertices; 0 or more.</param>
    /// <param name="nearestNeighbors">
    /// The number of ring neighbors of every vertex, <c>k</c>: half on each side. An even number from 0 up to, but
    /// not including, <paramref name="vertexCount"/>.
    /// </param>
    /// <param name="rewiringProbability">
    /// The probability that an edge is moved, from 0 (the ring stays as it is) to 1 (every edge is moved).
    /// </param>
    /// <param name="seed">
    /// The seed of the random numbers. With a seed, the graph is the same on every run and every machine; without
    /// one, it differs from call to call.
    /// </param>
    /// <returns>
    /// An undirected graph with exactly <c>n · k/2</c> edges. Each edge starts at vertex <c>u</c> and goes to
    /// <c>u + j</c>, counted around the ring, for <c>j</c> from 1 to <c>k/2</c>; a moved edge keeps <c>u</c> and gets a
    /// new end chosen uniformly from the vertices that are not <c>u</c> and not yet joined to it.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="vertexCount"/> is negative; <paramref name="nearestNeighbors"/> is negative, odd, or not
    /// less than <paramref name="vertexCount"/>; or <paramref name="rewiringProbability"/> is not between 0 and 1.
    /// </exception>
    /// <remarks>Takes <c>O(n · k)</c> time on average.</remarks>
    public static UndirectedGraph<int, Edge<int>> WattsStrogatz(int vertexCount, int nearestNeighbors, double rewiringProbability, int? seed = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(vertexCount);
        ArgumentOutOfRangeException.ThrowIfNegative(nearestNeighbors);
        if (nearestNeighbors % 2 != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(nearestNeighbors), nearestNeighbors, "nearestNeighbors must be even.");
        }

        if (nearestNeighbors > 0)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(nearestNeighbors, vertexCount);
        }

        ThrowIfNotProbability(rewiringProbability);

        var half = nearestNeighbors / 2;
        var edgeCount = ArraySize((long)vertexCount * half, nameof(nearestNeighbors));
        var random = CreateRandom(seed);

        // The edge from u to the j-th neighbor on its right is ends[(j - 1) * vertexCount + u].
        var ends = new int[edgeCount];
        var joined = new HashSet<long>(edgeCount);
        for (var step = 1; step <= half; step++)
        {
            for (var vertex = 0; vertex < vertexCount; vertex++)
            {
                var end = (vertex + step) % vertexCount;
                ends[((step - 1) * vertexCount) + vertex] = end;
                joined.Add(PairKey(vertex, end, vertexCount));
            }
        }

        var degrees = new int[vertexCount];
        Array.Fill(degrees, nearestNeighbors);
        for (var step = 1; step <= half; step++)
        {
            for (var vertex = 0; vertex < vertexCount; vertex++)
            {
                if (random.NextDouble() >= rewiringProbability || degrees[vertex] >= vertexCount - 1)
                {
                    continue;
                }

                int newEnd;
                do
                {
                    newEnd = random.Next(vertexCount);
                }
                while (newEnd == vertex || joined.Contains(PairKey(vertex, newEnd, vertexCount)));

                var slot = ((step - 1) * vertexCount) + vertex;
                var oldEnd = ends[slot];
                joined.Remove(PairKey(vertex, oldEnd, vertexCount));
                joined.Add(PairKey(vertex, newEnd, vertexCount));
                degrees[oldEnd]--;
                degrees[newEnd]++;
                ends[slot] = newEnd;
            }
        }

        var graph = CreateUndirected(vertexCount, edgeCount);
        for (var slot = 0; slot < edgeCount; slot++)
        {
            graph.AddEdge(new Edge<int>(slot % vertexCount, ends[slot]));
        }

        return graph;
    }

    private static Random CreateRandom(int? seed) => seed is { } value ? new Random(value) : new Random();

    private static void ThrowIfNotProbability(double probability, [CallerArgumentExpression(nameof(probability))] string? paramName = null)
    {
        if (!(probability is >= 0 and <= 1))
        {
            throw new ArgumentOutOfRangeException(paramName, probability, $"{paramName} must be between 0 and 1.");
        }
    }

    private static long PairKey(int first, int second, int vertexCount) =>
        first < second ? ((long)first * vertexCount) + second : ((long)second * vertexCount) + first;

    /// <summary>The expected number of edges, as a capacity hint; a graph expected to outgrow an array is refused.</summary>
    private static int ExpectedEdges(long pairCount, double probability, string paramName) =>
        ArraySize((long)Math.Ceiling(pairCount * probability), paramName);

    /// <summary>
    /// The pairs <c>(lower, higher)</c> of distinct vertices, each kept with <paramref name="probability"/>, ordered
    /// by <c>higher</c> and then by <c>lower</c>.
    /// </summary>
    private static IEnumerable<(int Lower, int Higher)> SampleOrderedPairs(long pairCount, double probability, Random random)
    {
        // Pair index i lies in row "higher", which starts at index higher(higher - 1)/2 and holds "higher" pairs.
        long rowStart = 0;
        var higher = 1;
        foreach (var index in SampleIndices(pairCount, probability, random))
        {
            while (index >= rowStart + higher)
            {
                rowStart += higher;
                higher++;
            }

            yield return ((int)(index - rowStart), higher);
        }
    }

    /// <summary>
    /// The indices <c>0</c> to <c>count − 1</c>, each kept with <paramref name="probability"/>, in increasing order.
    /// The gap to the next kept index follows a geometric distribution, so the cost is proportional to the number of
    /// indices kept rather than to <paramref name="count"/>.
    /// </summary>
    private static IEnumerable<long> SampleIndices(long count, double probability, Random random)
    {
        if (probability >= 1)
        {
            for (long every = 0; every < count; every++)
            {
                yield return every;
            }

            yield break;
        }

        var logMiss = Math.Log(1 - probability);
        if (logMiss == 0)
        {
            yield break;
        }

        var index = -1L;
        while (true)
        {
            // 1 - NextDouble() lies in (0, 1], so the logarithm is finite.
            var skip = Math.Floor(Math.Log(1 - random.NextDouble()) / logMiss);
            if (skip >= count - index - 1)
            {
                yield break;
            }

            index += 1 + (long)skip;
            yield return index;
        }
    }
}
