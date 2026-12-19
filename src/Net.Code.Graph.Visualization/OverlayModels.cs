using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Visualization;

/// <summary>Turns overlays into <see cref="OverlayModel"/>s by vertex and edge index, and checks them against the graph.</summary>
internal static class OverlayModels
{
    /// <summary>
    /// The overlays by index, or <see langword="null"/> when there are none, so a page without overlays keeps its data.
    /// </summary>
    /// <exception cref="ArgumentException">A name is used twice, or an overlay names a vertex or edge not in the graph.</exception>
    public static OverlayModel[]? Resolve<TVertex, TEdge>(
        IReadOnlyList<GraphOverlay<TVertex, TEdge>> overlays,
        TEdge[] edges,
        Dictionary<TVertex, int> vertexIndex,
        bool directed)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(overlays);
        if (overlays.Count == 0)
        {
            return null;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var overlay in overlays)
        {
            ArgumentNullException.ThrowIfNull(overlay, nameof(overlays));
            if (!names.Add(overlay.Name))
            {
                throw new ArgumentException($"Two overlays are named '{overlay.Name}'; overlay names must be unique.", nameof(overlays));
            }
        }

        var resolver = new Resolver<TVertex, TEdge>(edges, vertexIndex, directed);
        return [.. overlays.Select(resolver.Resolve)];
    }

    private sealed class Resolver<TVertex, TEdge>(TEdge[] edges, Dictionary<TVertex, int> vertexIndex, bool directed)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        private Dictionary<TEdge, List<int>>? _edgeIndex;
        private Dictionary<(int, int), List<int>>? _joining;

        public OverlayModel Resolve(GraphOverlay<TVertex, TEdge> overlay)
        {
            var name = overlay.Name;
            var edgeIds = overlay.Edges.SelectMany(edge => EdgeIds(name, edge)).ToList();
            var vertexIds = overlay.Vertices.Select(vertex => VertexId(name, vertex)).ToList();
            if (edgeIds.Count == 0 && overlay.Kind is GraphOverlayKind.Path or GraphOverlayKind.Cycle)
            {
                edgeIds.AddRange(JoiningEdges(vertexIds, closed: overlay.Kind == GraphOverlayKind.Cycle));
            }

            // The endpoints of a marked edge are marked too, after the vertices given, in edge order.
            var marked = new List<int>(vertexIds.Count + (edgeIds.Count * 2));
            var seen = new HashSet<int>();
            foreach (var v in vertexIds.Concat(edgeIds.SelectMany(e => (int[])[vertexIndex[edges[e].Source], vertexIndex[edges[e].Target]])))
            {
                if (seen.Add(v))
                {
                    marked.Add(v);
                }
            }

            var labels = overlay.VertexLabels.Select(pair => (Vertex: VertexId(name, pair.Key), Text: pair.Value)).OrderBy(pair => pair.Vertex).ToArray();
            return new OverlayModel(
                Name: name,
                Kind: overlay.Kind.ToString().ToLowerInvariant(),
                Vertices: [.. marked],
                Edges: [.. edgeIds.Distinct()],
                Groups: overlay.Groups.Count == 0 ? null : [.. overlay.Groups.Select(group => group.Select(vertex => VertexId(name, vertex)).ToArray())],
                LabelVertices: labels.Length == 0 ? null : [.. labels.Select(label => label.Vertex)],
                LabelTexts: labels.Length == 0 ? null : [.. labels.Select(label => label.Text)],
                Verification: overlay.Verification is { } verification ? Verification(name, verification) : null);
        }

        private OverlayVerificationModel Verification(string name, GraphOverlayVerification<TVertex, TEdge> verification) =>
            new(
                verification.IsValid,
                ClaimName(verification.Claim),
                [.. verification.Violations.Select(violation => new OverlayViolationModel(
                    violation.Message,
                    [.. violation.Vertices.Select(vertex => VertexId(name, vertex))],
                    [.. violation.Edges.SelectMany(edge => EdgeIds(name, edge)).Distinct()]))]);

        private static string ClaimName(CertificateClaim claim) => claim.ToString().ToLowerInvariant();

        private int VertexId(string overlay, TVertex vertex) =>
            vertexIndex.TryGetValue(vertex, out var id)
                ? id
                : throw new ArgumentException($"Overlay '{overlay}' marks vertex '{GraphView.FormatVertex(vertex)}', which the graph doesn't contain.", "options");

        private List<int> EdgeIds(string overlay, TEdge edge)
        {
            _edgeIndex ??= IndexEdges();
            return _edgeIndex.TryGetValue(edge, out var ids)
                ? ids
                : throw new ArgumentException(
                    $"Overlay '{overlay}' marks an edge from '{GraphView.FormatVertex(edge.Source)}' to '{GraphView.FormatVertex(edge.Target)}' that the graph doesn't contain.",
                    "options");
        }

        /// <summary>Classes match by reference, which keeps parallel edges apart; structs match by equality.</summary>
        private Dictionary<TEdge, List<int>> IndexEdges()
        {
            var comparer = typeof(TEdge).IsValueType
                ? EqualityComparer<TEdge>.Default
                : (IEqualityComparer<TEdge>)(object)ReferenceEqualityComparer.Instance;
            var index = new Dictionary<TEdge, List<int>>(edges.Length, comparer);
            for (var e = 0; e < edges.Length; e++)
            {
                if (!index.TryGetValue(edges[e], out var ids))
                {
                    index[edges[e]] = ids = [];
                }

                ids.Add(e);
            }

            return index;
        }

        /// <summary>Every edge from each vertex to the next (either way round when undirected), and back to the first when closed.</summary>
        private IEnumerable<int> JoiningEdges(List<int> walk, bool closed)
        {
            if (walk.Count < 2)
            {
                yield break;
            }

            _joining ??= IndexPairs();
            var steps = closed ? walk.Count : walk.Count - 1;
            for (var i = 0; i < steps; i++)
            {
                var (from, to) = (walk[i], walk[(i + 1) % walk.Count]);
                if (_joining.TryGetValue(Key(from, to), out var ids))
                {
                    foreach (var id in ids)
                    {
                        yield return id;
                    }
                }
            }
        }

        private Dictionary<(int, int), List<int>> IndexPairs()
        {
            var pairs = new Dictionary<(int, int), List<int>>();
            for (var e = 0; e < edges.Length; e++)
            {
                var key = Key(vertexIndex[edges[e].Source], vertexIndex[edges[e].Target]);
                if (!pairs.TryGetValue(key, out var ids))
                {
                    pairs[key] = ids = [];
                }

                ids.Add(e);
            }

            return pairs;
        }

        private (int, int) Key(int from, int to) => directed || from <= to ? (from, to) : (to, from);
    }
}
