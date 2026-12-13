using System.IO.Compression;
using System.Text;

namespace Net.Code.Graph.Playground;

/// <summary>
/// The playground state that fits in its address: which graph, which question and which vertices. Documentation pages
/// link to the playground with these addresses, and the playground keeps its own address in step so it can be shared.
/// </summary>
/// <remarks>
/// The query string carries <c>sample</c> (a sample name) or <c>graph</c> (the graph text, deflated and base64url
/// encoded), plus <c>ask</c> (an analysis key), <c>from</c> and <c>to</c> (vertex labels).
/// </remarks>
internal sealed record PlaygroundLink
{
    /// <summary>Gets the name of the sample to open, or <see langword="null"/> when <see cref="Graph"/> holds the text.</summary>
    public string? Sample { get; init; }

    /// <summary>Gets the graph text to open, or <see langword="null"/> to open <see cref="Sample"/>.</summary>
    public string? Graph { get; init; }

    /// <summary>Gets the key of the analysis to show, or <see langword="null"/> for the default.</summary>
    public string? Ask { get; init; }

    /// <summary>Gets the label of the vertex to start from.</summary>
    public string? From { get; init; }

    /// <summary>Gets the label of the vertex to end at.</summary>
    public string? To { get; init; }

    /// <summary>
    /// Reads a link from a query string, with or without its leading <c>?</c>. Unknown parameters are ignored, and a
    /// <c>graph</c> value that cannot be decoded is dropped.
    /// </summary>
    public static PlaygroundLink Parse(string? query)
    {
        var link = new PlaygroundLink();
        if (string.IsNullOrEmpty(query))
        {
            return link;
        }

        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            var name = separator < 0 ? pair : pair[..separator];
            var value = separator < 0 ? string.Empty : Uri.UnescapeDataString(pair[(separator + 1)..].Replace('+', ' '));
            link = name switch
            {
                "sample" => link with { Sample = value },
                "graph" => TryDecodeText(value, out var text) ? link with { Graph = text } : link,
                "ask" => link with { Ask = value },
                "from" => link with { From = value },
                "to" => link with { To = value },
                _ => link,
            };
        }

        return link;
    }

    /// <summary>Writes the link as a query string with a leading <c>?</c>, or an empty string when it holds nothing.</summary>
    public string ToQuery()
    {
        var parts = new List<string>();
        if (Graph is not null)
        {
            parts.Add("graph=" + EncodeText(Graph));
        }
        else if (Sample is not null)
        {
            parts.Add("sample=" + Uri.EscapeDataString(Sample));
        }

        Add("ask", Ask);
        Add("from", From);
        Add("to", To);
        return parts.Count == 0 ? string.Empty : "?" + string.Join('&', parts);

        void Add(string name, string? value)
        {
            if (value is not null)
            {
                parts.Add(name + "=" + Uri.EscapeDataString(value));
            }
        }
    }

    /// <summary>Compresses graph text into a URL-safe string: UTF-8, raw deflate, base64url without padding.</summary>
    public static string EncodeText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        using var buffer = new MemoryStream();
        using (var deflate = new DeflateStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            deflate.Write(Encoding.UTF8.GetBytes(text));
        }

        return Convert.ToBase64String(buffer.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>Reverses <see cref="EncodeText"/>.</summary>
    /// <returns><see langword="true"/> when the value decoded to text that is not empty.</returns>
    public static bool TryDecodeText(string value, out string text)
    {
        ArgumentNullException.ThrowIfNull(value);
        text = string.Empty;
        var base64 = value.Replace('-', '+').Replace('_', '/');
        base64 = base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '=');
        try
        {
            using var deflate = new DeflateStream(new MemoryStream(Convert.FromBase64String(base64)), CompressionMode.Decompress);
            using var reader = new StreamReader(deflate, Encoding.UTF8);
            text = reader.ReadToEnd();
            return text.Length > 0;
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException)
        {
            return false;
        }
    }
}
