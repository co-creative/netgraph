using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Net.Code.Graph.Visualization;

/// <summary>An HTTP response of the live view: a status code, a body and, for redirects, a location.</summary>
internal sealed record GraphViewResponse(int StatusCode, string ContentType, byte[] Body, string? Location = null)
{
    public static GraphViewResponse Text(int statusCode, string message) =>
        new(statusCode, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(message));
}

/// <summary>The request line and <c>Host</c> header of an HTTP/1.x request.</summary>
internal sealed record GraphViewRequest(string Method, string Target, string? Host)
{
    /// <summary>
    /// Parses a request head: the request line and header lines, each ended by CRLF. Returns <see langword="null"/>
    /// when the head is malformed.
    /// </summary>
    public static GraphViewRequest? Parse(string head)
    {
        var lines = head.Split("\r\n");
        var requestLine = lines[0].Split(' ');
        if (requestLine.Length != 3 || requestLine[0].Length == 0 || !requestLine[1].StartsWith('/') || !requestLine[2].StartsWith("HTTP/1.", StringComparison.Ordinal))
        {
            return null;
        }

        string? host = null;
        foreach (var line in lines.AsSpan(1))
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0 && line.AsSpan(0, colon).Equals("Host", StringComparison.OrdinalIgnoreCase))
            {
                if (host is not null)
                {
                    return null; // two Host headers: refuse rather than guess
                }

                host = line[(colon + 1)..].Trim();
            }
        }

        return new(requestLine[0], requestLine[1], host);
    }
}

/// <summary>
/// Answers the requests of a live view: the page itself at <c>/{token}/</c> and one shortest-path tree at
/// <c>/{token}/tree?from={index}</c>. Everything else is refused, so only a page that knows the random token, which
/// only the user's own address bar has, can ask anything.
/// </summary>
internal sealed class GraphViewRequestHandler
{
    private readonly byte[] _page;
    private readonly byte[] _token;
    private readonly string _root;
    private readonly IRouteSource _routes;
    private readonly string _host;

    /// <summary>Creates a handler.</summary>
    /// <param name="html">The page to serve.</param>
    /// <param name="token">The secret first path segment.</param>
    /// <param name="routes">Answers route questions.</param>
    /// <param name="host">The only <c>Host</c> header accepted, such as <c>127.0.0.1:5000</c>; it stops DNS rebinding.</param>
    public GraphViewRequestHandler(string html, string token, IRouteSource routes, string host)
    {
        ArgumentException.ThrowIfNullOrEmpty(token);
        _page = Encoding.UTF8.GetBytes(html);
        _token = Encoding.UTF8.GetBytes(token);
        _root = $"/{token}/";
        _routes = routes;
        _host = host;
    }

    public GraphViewResponse Handle(GraphViewRequest request)
    {
        if (!string.Equals(request.Host, _host, StringComparison.OrdinalIgnoreCase))
        {
            return GraphViewResponse.Text(400, "Unexpected host.");
        }

        var query = request.Target.IndexOf('?', StringComparison.Ordinal);
        var path = query < 0 ? request.Target : request.Target[..query];
        var segments = path.Split('/');
        // segments[0] is empty: the path starts with "/".
        if (segments.Length < 2 || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(segments[1]), _token))
        {
            return GraphViewResponse.Text(404, "Not found.");
        }

        if (request.Method is not ("GET" or "HEAD"))
        {
            return GraphViewResponse.Text(405, "Only GET and HEAD are supported.");
        }

        var rest = string.Join('/', segments.AsSpan(2));
        return rest switch
        {
            // Without the trailing slash, the page's relative requests would leave the token behind.
            _ when segments.Length == 2 => new(308, "text/plain; charset=utf-8", [], _root),
            "" => new(200, "text/html; charset=utf-8", _page),
            "tree" => Tree(query < 0 ? string.Empty : request.Target[(query + 1)..]),
            _ => GraphViewResponse.Text(404, "Not found."),
        };
    }

    private GraphViewResponse Tree(string query)
    {
        string? from = null;
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = pair.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0 && pair.AsSpan(0, equals).SequenceEqual("from"))
            {
                from = pair[(equals + 1)..];
            }
        }

        if (!int.TryParse(from, NumberStyles.None, CultureInfo.InvariantCulture, out var source) || source >= _routes.VertexCount)
        {
            return GraphViewResponse.Text(400, $"Give the source vertex as from=<index>, an index from 0 to {_routes.VertexCount - 1}.");
        }

        Routes tree;
        try
        {
            tree = _routes.TreeFrom(source);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or OverflowException)
        {
            // An answer with a reason, which the page shows, rather than a dropped connection that reads as "server stopped".
            return GraphViewResponse.Text(500, $"The route could not be computed: {exception.Message}");
        }

        return new(200, "application/json; charset=utf-8", JsonSerializer.SerializeToUtf8Bytes(tree, ViewModelJson.Options));
    }
}
