using System.Numerics;

namespace Net.Code.Graph.Core;

/// <summary>
/// Extracts one negative cycle as a witness, for algorithms that have detected that one exists. Runs only in that
/// failure case, so the normal path of the algorithms does not change.
/// </summary>
/// <remarks>
/// Bellman-Ford rounds continue on copies of the caller's distances and parent edges. Every cycle in the parent graph
/// of such a run is negative, and a reachable negative cycle puts a cycle into the parent graph within one round
/// after |V| - 1 rounds, so at most |V| + 1 further rounds are needed: O(V * E) time and O(V) memory.
/// </remarks>
internal static class NegativeCycleCore
{
    /// <summary>
    /// Continues Bellman-Ford from the state after <c>|V| - 1</c> rounds and returns the edge ids of one negative
    /// cycle reachable from the source, in cycle order, or an empty array when none appears.
    /// </summary>
    public static int[] FromBellmanFordState<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, Func<TEdge, TCost> weight, TCost[] cost, int[] parentEdge, bool[] reached)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var weights = new TCost[topology.EdgeCount];
        for (var e = 0; e < weights.Length; e++)
        {
            weights[e] = weight(topology.Edges[e]);
        }

        return Search(topology, weights, [.. cost], [.. parentEdge], [.. reached]);
    }

    /// <summary>
    /// Runs Bellman-Ford from a virtual source joined to every vertex by a zero-weight edge, and returns the edge ids
    /// of one negative cycle anywhere in the graph, in cycle order, or an empty array when there is none.
    /// </summary>
    public static int[] Anywhere<TVertex, TEdge, TCost>(Topology<TVertex, TEdge> topology, TCost[] weights)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var n = topology.VertexCount;
        var parentEdge = new int[n];
        parentEdge.AsSpan().Fill(-1);
        var reached = new bool[n];
        reached.AsSpan().Fill(true);
        return Search(topology, weights, new TCost[n], parentEdge, reached);
    }

    private static int[] Search<TVertex, TEdge, TCost>(
        Topology<TVertex, TEdge> topology, TCost[] weights, TCost[] cost, int[] parentEdge, bool[] reached)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
        where TCost : struct, INumber<TCost>
    {
        var n = topology.VertexCount;
        var sources = topology.Sources;
        var targets = topology.Targets;
        var state = new byte[n];
        for (var round = 0; round <= n + 1; round++)
        {
            var changed = false;
            try
            {
                for (var e = 0; e < weights.Length; e++)
                {
                    var s = sources[e];
                    if (!reached[s])
                    {
                        continue;
                    }

                    var candidate = checked(cost[s] + weights[e]);
                    var t = targets[e];
                    if (!reached[t] || candidate < cost[t])
                    {
                        reached[t] = true;
                        cost[t] = candidate;
                        parentEdge[t] = e;
                        changed = true;
                    }
                }
            }
            catch (OverflowException)
            {
                // Distances fell past the cost type's range; whatever cycle the parent graph holds now is the answer.
                return ParentCycle(sources, parentEdge, state);
            }

            var cycle = ParentCycle(sources, parentEdge, state);
            if (cycle.Length > 0 || !changed)
            {
                return cycle;
            }
        }

        return [];
    }

    /// <summary>Finds a cycle in the parent graph (each vertex points to the source of its parent edge) in O(V).</summary>
    private static int[] ParentCycle(int[] sources, int[] parentEdge, byte[] state)
    {
        const byte Unvisited = 0, OnWalk = 1, Done = 2;
        Array.Clear(state);
        for (var start = 0; start < state.Length; start++)
        {
            var v = start;
            while (v >= 0 && state[v] == Unvisited)
            {
                state[v] = OnWalk;
                v = parentEdge[v] < 0 ? -1 : sources[parentEdge[v]];
            }

            if (v >= 0 && state[v] == OnWalk)
            {
                // v is on a cycle: collect it backwards along the parent edges, then reverse into forward order.
                var cycle = new List<int>();
                var current = v;
                do
                {
                    var edge = parentEdge[current];
                    cycle.Add(edge);
                    current = sources[edge];
                }
                while (current != v);

                cycle.Reverse();
                return [.. cycle];
            }

            for (v = start; v >= 0 && state[v] == OnWalk; v = parentEdge[v] < 0 ? -1 : sources[parentEdge[v]])
            {
                state[v] = Done;
            }
        }

        return [];
    }
}
