using Net.Code.Graph.Abstractions;

namespace Net.Code.Graph.UnitTests.Oracles;

/// <summary>
/// Frozen copies of the dictionary-based algorithm implementations as they were before the
/// id-based rewrite (commit 7073740). They are deliberately simple and serve as test oracles:
/// randomized differential tests compare the optimized cores against them.
/// Do not optimize or "fix" this file; its value is that it does not change.
/// </summary>
internal static class LegacyAlgorithms
{
    internal sealed record PathTree<TVertex>(
        TVertex Source,
        Dictionary<TVertex, double> Distances,
        Dictionary<TVertex, TVertex> Predecessors)
        where TVertex : notnull
    {
        public IReadOnlyList<TVertex>? PathTo(TVertex target, IEqualityComparer<TVertex> comparer)
        {
            if (!Distances.ContainsKey(target))
            {
                return null;
            }

            var stack = new Stack<TVertex>();
            var current = target;
            stack.Push(current);
            while (!comparer.Equals(current, Source))
            {
                if (!Predecessors.TryGetValue(current, out current!))
                {
                    return null;
                }

                stack.Push(current);
            }

            return [.. stack];
        }
    }

    public static List<TVertex> BreadthFirst<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex start, IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var visited = new HashSet<TVertex>(comparer) { start };
        var queue = new Queue<TVertex>();
        var order = new List<TVertex>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            order.Add(current);
            foreach (var edge in graph.OutEdges(current))
            {
                if (visited.Add(edge.Target))
                {
                    queue.Enqueue(edge.Target);
                }
            }
        }

        return order;
    }

    public static List<TVertex> DepthFirst<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph, TVertex start, IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var visited = new HashSet<TVertex>(comparer);
        var stack = new Stack<TVertex>();
        var order = new List<TVertex>();
        stack.Push(start);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!visited.Add(current))
            {
                continue;
            }

            order.Add(current);
            var outEdges = graph.OutEdges(current).ToArray();
            for (var i = outEdges.Length - 1; i >= 0; i--)
            {
                if (!visited.Contains(outEdges[i].Target))
                {
                    stack.Push(outEdges[i].Target);
                }
            }
        }

        return order;
    }

    public static PathTree<TVertex> Dijkstra<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        Func<TEdge, double> weight,
        IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var distances = new Dictionary<TVertex, double>(comparer) { [source] = 0d };
        var predecessors = new Dictionary<TVertex, TVertex>(comparer);
        var queue = new PriorityQueue<TVertex, (double Distance, long Sequence)>();
        var settled = new HashSet<TVertex>(comparer);
        long sequence = 0;
        queue.Enqueue(source, (0d, sequence++));
        while (queue.TryDequeue(out var current, out var priority))
        {
            if (!distances.TryGetValue(current, out var currentDistance) || priority.Distance > currentDistance)
            {
                continue;
            }

            if (!settled.Add(current))
            {
                continue;
            }

            foreach (var edge in graph.OutEdges(current))
            {
                var tentative = currentDistance + weight(edge);
                if (!distances.TryGetValue(edge.Target, out var existing) || tentative < existing)
                {
                    distances[edge.Target] = tentative;
                    predecessors[edge.Target] = current;
                    queue.Enqueue(edge.Target, (tentative, sequence++));
                }
            }
        }

        return new(source, distances, predecessors);
    }

    public static PathTree<TVertex> BellmanFord<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        TVertex source,
        Func<TEdge, double> weight,
        IEqualityComparer<TVertex> comparer,
        out HashSet<TVertex> negativeCycleVertices)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var distances = new Dictionary<TVertex, double>(comparer) { [source] = 0d };
        var predecessors = new Dictionary<TVertex, TVertex>(comparer);
        var vertexCount = graph.Vertices.Count();
        for (var i = 0; i < vertexCount - 1; i++)
        {
            var changed = false;
            foreach (var edge in graph.Edges)
            {
                if (!distances.TryGetValue(edge.Source, out var sourceDistance))
                {
                    continue;
                }

                var tentative = sourceDistance + weight(edge);
                if (!distances.TryGetValue(edge.Target, out var targetDistance) || tentative < targetDistance)
                {
                    distances[edge.Target] = tentative;
                    predecessors[edge.Target] = edge.Source;
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }

        negativeCycleVertices = new HashSet<TVertex>(comparer);
        foreach (var edge in graph.Edges)
        {
            if (!distances.TryGetValue(edge.Source, out var sourceDistance))
            {
                continue;
            }

            var tentative = sourceDistance + weight(edge);
            if (!distances.TryGetValue(edge.Target, out var targetDistance) || tentative < targetDistance)
            {
                negativeCycleVertices.Add(edge.Source);
                negativeCycleVertices.Add(edge.Target);
            }
        }

        return new(source, distances, predecessors);
    }

    public static (List<TVertex> Order, List<TVertex> CycleVertices) TopologicalSort<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph, IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = graph.Vertices.ToList();
        var inDegree = vertices.ToDictionary(v => v, _ => 0, comparer);
        foreach (var edge in graph.Edges)
        {
            inDegree[edge.Target]++;
        }

        var queue = new Queue<TVertex>(vertices.Where(v => inDegree[v] == 0));
        var order = new List<TVertex>();
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            order.Add(current);
            foreach (var edge in graph.OutEdges(current))
            {
                if (--inDegree[edge.Target] == 0)
                {
                    queue.Enqueue(edge.Target);
                }
            }
        }

        return (order, order.Count == vertices.Count ? [] : vertices.Where(v => inDegree[v] > 0).ToList());
    }

    public static List<List<TVertex>> StronglyConnectedComponents<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph, IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = graph.Vertices.ToList();
        var reverse = vertices.ToDictionary(v => v, _ => new List<TVertex>(), comparer);
        foreach (var edge in graph.Edges)
        {
            reverse[edge.Target].Add(edge.Source);
        }

        var visited = new HashSet<TVertex>(comparer);
        var finish = new List<TVertex>();
        foreach (var vertex in vertices)
        {
            Visit(vertex);
        }

        visited.Clear();
        var components = new List<List<TVertex>>();
        for (var i = finish.Count - 1; i >= 0; i--)
        {
            if (visited.Contains(finish[i]))
            {
                continue;
            }

            var component = new List<TVertex>();
            Collect(finish[i], component);
            components.Add(component);
        }

        return components;

        void Visit(TVertex vertex)
        {
            if (!visited.Add(vertex))
            {
                return;
            }

            foreach (var edge in graph.OutEdges(vertex))
            {
                Visit(edge.Target);
            }

            finish.Add(vertex);
        }

        void Collect(TVertex vertex, List<TVertex> component)
        {
            visited.Add(vertex);
            component.Add(vertex);
            foreach (var predecessor in reverse[vertex])
            {
                if (!visited.Contains(predecessor))
                {
                    Collect(predecessor, component);
                }
            }
        }
    }

    public static List<List<TVertex>> WeaklyConnectedComponents<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph, IEqualityComparer<TVertex> comparer)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        var vertices = graph.Vertices.ToList();
        var adjacency = vertices.ToDictionary(v => v, _ => new List<TVertex>(), comparer);
        foreach (var edge in graph.Edges)
        {
            adjacency[edge.Source].Add(edge.Target);
            if (!comparer.Equals(edge.Source, edge.Target))
            {
                adjacency[edge.Target].Add(edge.Source);
            }
        }

        var visited = new HashSet<TVertex>(comparer);
        var components = new List<List<TVertex>>();
        foreach (var root in vertices)
        {
            if (!visited.Add(root))
            {
                continue;
            }

            var queue = new Queue<TVertex>();
            var component = new List<TVertex>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                component.Add(current);
                foreach (var neighbor in adjacency[current])
                {
                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            components.Add(component);
        }

        return components;
    }
}
