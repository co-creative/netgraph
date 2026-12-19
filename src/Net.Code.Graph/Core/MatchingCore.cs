namespace Net.Code.Graph.Core;

/// <summary>Matching kernels on an undirected <see cref="Topology{TVertex, TEdge}"/>.</summary>
internal static class MatchingCore
{
    private const int Unmatched = -1;
    private const int Infinite = int.MaxValue;

    /// <summary>Takes every edge, in id order, whose endpoints are both still free. Self-loops are skipped.</summary>
    /// <returns>The chosen edge ids and the matched vertex ids, each in the order they were chosen.</returns>
    public static (List<int> Edges, List<int> Vertices) GreedyMaximal<TVertex, TEdge>(Topology<TVertex, TEdge> topology)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var matched = new bool[topology.VertexCount];
        var edges = new List<int>();
        var vertices = new List<int>();
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var source = topology.Sources[e];
            var target = topology.Targets[e];
            if (source == target || matched[source] || matched[target])
            {
                continue;
            }

            matched[source] = matched[target] = true;
            edges.Add(e);
            vertices.Add(source);
            vertices.Add(target);
        }

        return (edges, vertices);
    }

    /// <summary>
    /// Hopcroft-Karp: alternates a breadth-first layering from the free left vertices with depth-first augmentation
    /// from each free left vertex, in id order, until no free right vertex is reachable. The depth-first search uses an
    /// explicit stack, so long augmenting paths cannot overflow the call stack.
    /// </summary>
    /// <param name="topology">The graph.</param>
    /// <param name="isLeft">Partition of every vertex id.</param>
    /// <param name="cancellationToken">Checked once per phase.</param>
    /// <returns>The matched edge id of every vertex id, or -1; only entries of left vertices are set.</returns>
    /// <exception cref="ArgumentException">An edge does not cross the partition.</exception>
    public static int[] HopcroftKarp<TVertex, TEdge>(Topology<TVertex, TEdge> topology, bool[] isLeft, CancellationToken cancellationToken)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var sources = topology.Sources;
        var targets = topology.Targets;

        // Adjacency of left vertices only: right endpoint and edge id, in edge id order.
        var offsets = new int[n + 1];
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            if (isLeft[sources[e]] == isLeft[targets[e]])
            {
                throw new ArgumentException("All edges must cross the two partitions defined by isLeftPartition.", "isLeftPartition");
            }

            offsets[(isLeft[sources[e]] ? sources[e] : targets[e]) + 1]++;
        }

        for (var v = 0; v < n; v++)
        {
            offsets[v + 1] += offsets[v];
        }

        var rights = new int[topology.EdgeCount];
        var edgeIds = new int[topology.EdgeCount];
        var fill = offsets.AsSpan(0, n).ToArray();
        for (var e = 0; e < topology.EdgeCount; e++)
        {
            var (left, right) = isLeft[sources[e]] ? (sources[e], targets[e]) : (targets[e], sources[e]);
            var slot = fill[left]++;
            rights[slot] = right;
            edgeIds[slot] = e;
        }

        var leftVertices = new List<int>();
        for (var v = 0; v < n; v++)
        {
            if (isLeft[v])
            {
                leftVertices.Add(v);
            }
        }

        var pairOfLeft = new int[n];
        var pairOfRight = new int[n];
        var pairEdge = new int[n];
        pairOfLeft.AsSpan().Fill(Unmatched);
        pairOfRight.AsSpan().Fill(Unmatched);
        pairEdge.AsSpan().Fill(Unmatched);
        var distance = new int[n];
        var queue = new int[n];
        var stack = new int[n];
        var cursor = new int[n];

        while (BuildLayers())
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var left in leftVertices)
            {
                if (pairOfLeft[left] == Unmatched)
                {
                    Augment(left);
                }
            }
        }

        return pairEdge;

        bool BuildLayers()
        {
            int head = 0, tail = 0;
            foreach (var left in leftVertices)
            {
                if (pairOfLeft[left] != Unmatched)
                {
                    distance[left] = Infinite;
                }
                else
                {
                    distance[left] = 0;
                    queue[tail++] = left;
                }
            }

            var foundFreeRight = false;
            while (head < tail)
            {
                var left = queue[head++];
                for (var slot = offsets[left]; slot < offsets[left + 1]; slot++)
                {
                    var matchedLeft = pairOfRight[rights[slot]];
                    if (matchedLeft == Unmatched)
                    {
                        foundFreeRight = true;
                    }
                    else if (distance[matchedLeft] == Infinite)
                    {
                        distance[matchedLeft] = distance[left] + 1;
                        queue[tail++] = matchedLeft;
                    }
                }
            }

            return foundFreeRight;
        }

        // Depth-first search for an augmenting path along the layers. A frame's cursor points just past the slot it is
        // trying, so on success every frame pairs with the right vertex of slot cursor - 1, deepest frame first.
        void Augment(int root)
        {
            var depth = 0;
            stack[depth++] = root;
            cursor[root] = offsets[root];
            while (depth > 0)
            {
                var left = stack[depth - 1];
                if (cursor[left] == offsets[left + 1])
                {
                    distance[left] = Infinite;
                    depth--;
                    continue;
                }

                var slot = cursor[left]++;
                var matchedLeft = pairOfRight[rights[slot]];
                if (matchedLeft == Unmatched)
                {
                    for (var frame = depth - 1; frame >= 0; frame--)
                    {
                        var member = stack[frame];
                        var taken = cursor[member] - 1;
                        pairOfLeft[member] = rights[taken];
                        pairOfRight[rights[taken]] = member;
                        pairEdge[member] = edgeIds[taken];
                    }

                    return;
                }

                if (distance[matchedLeft] == unchecked(distance[left] + 1))
                {
                    stack[depth++] = matchedLeft;
                    cursor[matchedLeft] = offsets[matchedLeft];
                }
            }
        }
    }

    /// <summary>
    /// König's theorem: from a maximum bipartite matching, builds a vertex cover of the same size in O(V + E). Z is the
    /// set of vertices reachable from the free left vertices along alternating paths (left to right over any edge, right
    /// to left over the matching edge); the cover is the left vertices outside Z and the right vertices inside it.
    /// </summary>
    /// <param name="topology">The graph; every edge crosses the partition.</param>
    /// <param name="isLeft">Partition of every vertex id.</param>
    /// <param name="pairEdge">The matched edge id of every left vertex, or -1, as returned by <see cref="HopcroftKarp"/>.</param>
    /// <returns>The cover's vertex ids in id order.</returns>
    public static int[] KonigCover<TVertex, TEdge>(Topology<TVertex, TEdge> topology, bool[] isLeft, int[] pairEdge)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var n = topology.VertexCount;
        var partnerOfRight = new int[n];
        partnerOfRight.AsSpan().Fill(Unmatched);
        var reached = new bool[n];
        var queue = new int[n];
        int head = 0, tail = 0;
        for (var v = 0; v < n; v++)
        {
            if (!isLeft[v])
            {
                continue;
            }

            if (pairEdge[v] == Unmatched)
            {
                reached[v] = true;
                queue[tail++] = v;
            }
            else
            {
                partnerOfRight[topology.Opposite(pairEdge[v], v)] = v;
            }
        }

        while (head < tail)
        {
            var left = queue[head++];
            for (var slot = topology.Offsets[left]; slot < topology.Offsets[left + 1]; slot++)
            {
                var right = topology.Neighbors[slot];
                if (reached[right])
                {
                    continue;
                }

                reached[right] = true;
                var partner = partnerOfRight[right];
                if (partner != Unmatched && !reached[partner])
                {
                    reached[partner] = true;
                    queue[tail++] = partner;
                }
            }
        }

        var cover = new List<int>();
        for (var v = 0; v < n; v++)
        {
            if (isLeft[v] != reached[v])
            {
                cover.Add(v);
            }
        }

        return [.. cover];
    }
}
