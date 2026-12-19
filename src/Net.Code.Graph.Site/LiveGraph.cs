using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Visualization;

namespace Net.Code.Graph.Site;

/// <summary>
/// The options of a live graph block, written after the language of a fenced code block:
/// <c>```dot live view=weak from=A to=F height=420</c>. GitHub shows such a block as plain DOT; the site shows the
/// source next to the interactive view and links it to the playground.
/// </summary>
/// <param name="View">The graph view to open (<c>graphView</c> lens key), or <see langword="null"/> for the default.</param>
/// <param name="From">The vertex to select, by label.</param>
/// <param name="To">The vertex to route to, by label.</param>
/// <param name="Ask">The playground question to open; derived from the view when absent.</param>
/// <param name="Height">The height of the view in pixels.</param>
/// <param name="Bare">Whether to show the view alone, without its source and links (the word <c>bare</c>).</param>
internal sealed record LiveOptions(string? View, string? From, string? To, string? Ask, int Height, bool Bare = false)
{
    private static readonly Dictionary<string, string> AskByView = new(StringComparer.Ordinal)
    {
        ["layers"] = "order",
        ["components"] = "components",
        ["cycles"] = "cycles",
        ["weak"] = "weak",
        ["tree"] = "tree",
        ["influence"] = "rank",
        ["coloring"] = "coloring",
        ["communities"] = "communities",
    };

    /// <summary>
    /// Reads the options from the words after the language, or returns <see langword="null"/> when the block is not live.
    /// </summary>
    public static LiveOptions? Parse(string? info, string? arguments)
    {
        if (!string.Equals(info, "dot", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(arguments))
        {
            return null;
        }

        var words = Tokenize(arguments);
        if (words.Count == 0 || words[0] != "live")
        {
            return null;
        }

        var values = words.Skip(1)
            .Select(word => word.Split('=', 2))
            .Where(pair => pair.Length == 2)
            .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.Ordinal);
        string? Get(string key) => values.TryGetValue(key, out var value) && value.Length > 0 ? value : null;
        var height = int.TryParse(Get("height"), NumberStyles.None, CultureInfo.InvariantCulture, out var h) ? Math.Clamp(h, 200, 900) : 420;
        return new LiveOptions(Get("view"), Get("from"), Get("to"), Get("ask"), height, words.Contains("bare"));
    }

    /// <summary>Gets the playground question: <see cref="Ask"/>, else the one that matches the view or the vertices.</summary>
    public string? PlaygroundQuestion =>
        Ask ?? (View is not null && AskByView.TryGetValue(View, out var ask) ? ask : To is not null ? "path" : From is not null ? "bfs" : null);

    /// <summary>Gets the URL fragment that opens the view in this state, such as <c>#view=weak&amp;from=A</c>.</summary>
    public string Fragment
    {
        get
        {
            var parts = new List<string>();
            if (View is not null)
            {
                parts.Add("view=" + Uri.EscapeDataString(View));
            }

            if (From is not null)
            {
                parts.Add("from=" + Uri.EscapeDataString(From));
            }

            if (To is not null)
            {
                parts.Add("to=" + Uri.EscapeDataString(To));
            }

            return parts.Count == 0 ? string.Empty : "#" + string.Join('&', parts);
        }
    }

    private static List<string> Tokenize(string text)
    {
        var words = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        foreach (var c in text)
        {
            if (c == '"')
            {
                quoted = !quoted;
            }
            else if (char.IsWhiteSpace(c) && !quoted)
            {
                if (current.Length > 0)
                {
                    words.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
        {
            words.Add(current.ToString());
        }

        return words;
    }
}

/// <summary>
/// Renders graph text into a standalone graph view page and builds the playground address for the same text.
/// </summary>
internal static class LiveGraph
{
    /// <summary>
    /// Renders the interactive view of a graph, as <c>graph view</c> would.
    /// </summary>
    /// <returns>The page, or the reason the text could not be read.</returns>
    public static (string? Html, string? Error) Render(string text)
    {
        GraphDocument document;
        try
        {
            document = GraphReader.Read(text);
        }
        catch (Exception exception) when (exception is FormatException or NotSupportedException)
        {
            return (null, exception.Message);
        }

        var weightKey = document.InferWeightAttribute();
        var options = new GraphViewOptions<string, AttributedEdge>
        {
            Title = document.GraphAttributes.TryGetValue("label", out var label) ? label : "Graph",
            EdgeWeight = weightKey is null ? null : edge => edge.TryGetNumber(weightKey, out var value) ? value : 1,
        };
        var html = document.IsDirected
            ? GraphView.ToHtml(document.DirectedGraph!, options)
            : GraphView.ToHtml(document.UndirectedGraph!, options);
        return (html, null);
    }

    /// <summary>A short, stable file name for a view of this text, such as <c>a1b2c3d4e5.html</c>.</summary>
    public static string FileName(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(text))))[..12] + ".html";

    /// <summary>
    /// The playground query for the text: <c>?sample=name</c> when it is one of the samples, else <c>?graph=…</c>. A
    /// block that copies a sample without the <c>//</c> comment the sample opens with still counts as that sample.
    /// </summary>
    public static string PlaygroundQuery(string text, LiveOptions options, IReadOnlyDictionary<string, string> samples)
    {
        ArgumentNullException.ThrowIfNull(options);
        var normalized = Normalize(text);
        var sample = samples.FirstOrDefault(pair => Normalize(pair.Value) == normalized || WithoutLeadingComment(pair.Value) == normalized).Key;
        var parts = new List<string> { sample is null ? "graph=" + EncodeText(normalized) : "sample=" + Uri.EscapeDataString(sample) };
        if (options.PlaygroundQuestion is { } ask)
        {
            parts.Add("ask=" + Uri.EscapeDataString(ask));
        }

        if (options.From is not null)
        {
            parts.Add("from=" + Uri.EscapeDataString(options.From));
        }

        if (options.To is not null)
        {
            parts.Add("to=" + Uri.EscapeDataString(options.To));
        }

        return "?" + string.Join('&', parts);
    }

    /// <summary>
    /// Compresses text the way the playground expects in its <c>graph</c> parameter: UTF-8, raw deflate, base64url
    /// without padding. The playground's <c>PlaygroundLink</c> reverses it; a unit test keeps the two in step.
    /// </summary>
    public static string EncodeText(string text)
    {
        using var buffer = new MemoryStream();
        using (var deflate = new DeflateStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            deflate.Write(Encoding.UTF8.GetBytes(text));
        }

        return Convert.ToBase64String(buffer.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string WithoutLeadingComment(string text) =>
        Normalize(string.Join('\n', text.ReplaceLineEndings("\n").Split('\n').SkipWhile(line => line.TrimStart().StartsWith("//", StringComparison.Ordinal))));

    private static string Normalize(string text) => text.ReplaceLineEndings("\n").Trim() + "\n";
}
