using Net.Code.Graph.Algorithms.Verification;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.UnitTests.Visualization;

/// <summary>
/// The page side of overlays. The tests have no browser, so they check the data the page gets and the script's
/// contract in its source; the drawing itself is checked by hand in both renderers and the live view.
/// </summary>
public sealed class GraphViewOverlayPageTests
{
    [Fact]
    public void Overlays_become_views_keyed_by_name_and_the_page_opens_on_the_first()
    {
        var html = GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)]));

        Assert.Contains("key: `overlay:${o.name}`", html, StringComparison.Ordinal);
        Assert.Contains("let lens = overlays.length ? overlays[0].key : \"structure\";", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Fragment_names_the_plain_view_when_the_page_has_overlays()
    {
        var html = GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)]));

        // #view=overlay:<name> goes through setLens like every other view key; with overlays, view=structure is kept.
        Assert.Contains("if (view) setLens(view);", html, StringComparison.Ordinal);
        Assert.Contains("if (state.view !== \"structure\" || overlays.length) params.set(\"view\", state.view);", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Hostile_overlay_names_labels_and_messages_stay_data()
    {
        const string evil = "</script><script>alert(1)</script>";
        var graph = Graph.CreateDirected<string>([("a", "b")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays =
            [
                new(evil, GraphOverlayKind.Highlight, ["a"], [])
                {
                    VertexLabels = new Dictionary<string, string> { ["a"] = evil },
                    Verification = new(CertificateClaim.Optimal, [new GraphOverlayViolation<string, Edge<string>>(evil, ["b"], [])]),
                },
            ],
        };

        var html = GraphView.ToHtml(graph, options);

        Assert.DoesNotContain("<script>alert(1)", html, StringComparison.Ordinal);
        var overlay = GraphViewTests.Data(html).GetProperty("overlays")[0];
        Assert.Equal(evil, overlay.GetProperty("name").GetString());
        // Everything user-written reaches the page's HTML through escapeHtml.
        Assert.Contains("${escapeHtml(l.name)}", html, StringComparison.Ordinal);
        Assert.Contains("<strong>${escapeHtml(o.name)}.</strong>", html, StringComparison.Ordinal);
        Assert.Contains("<li>${escapeHtml(violation.message)}</li>", html, StringComparison.Ordinal);
        Assert.Contains("${escapeHtml(text)}", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Verification_shows_a_badge_when_valid_and_the_violations_otherwise()
    {
        var graph = Graph.CreateDirected<string>([("a", "b")]);
        var options = new GraphViewOptions<string, Edge<string>>
        {
            Overlays =
            [
                new("good", GraphOverlayKind.Path, ["a", "b"], []) { Verification = new(CertificateClaim.Optimal, []) },
                new("bad", GraphOverlayKind.Path, ["a", "b"], [])
                {
                    Verification = new(CertificateClaim.Optimal, [new GraphOverlayViolation<string, Edge<string>>("too short", [], [graph.Edges[0]])]),
                },
            ],
        };

        var html = GraphView.ToHtml(graph, options);
        var overlays = GraphViewTests.Data(html).GetProperty("overlays");

        Assert.True(overlays[0].GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.False(overlays[1].GetProperty("verification").GetProperty("valid").GetBoolean());
        Assert.Equal(0, overlays[1].GetProperty("verification").GetProperty("violations")[0].GetProperty("edges")[0].GetInt32());
        Assert.Contains("verification.valid && verification.claim !== \"unverifiable\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"badge\">verified: ${escapeHtml(verification.claim)}", html, StringComparison.Ordinal);
        Assert.Contains("layers.push({ list: overlay.alarmEdges, color: ALARM", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Number_keys_beyond_the_views_do_nothing()
    {
        var html = GraphView.ToHtml(Graph.CreateDirected<int>([(1, 2)]));

        Assert.Contains("/^[1-9]$/.test(ev.key) && lenses[+ev.key - 1]", html, StringComparison.Ordinal);
    }
}
