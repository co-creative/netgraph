using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Net.Code.Graph.Visualization;

/// <summary>
/// Serves the interactive page of <see cref="GraphView"/> from this machine and answers its route questions on
/// demand, so routes work at any graph size.
/// </summary>
/// <remarks>
/// <para>
/// The server listens on the loopback address (<c>127.0.0.1</c>) only, on a free port, and answers only under a random
/// path segment that is part of <see cref="Url"/>. Other machines cannot connect, and other pages in the browser cannot
/// guess the address. It serves the page and, when a vertex is clicked, that vertex's shortest-path tree; nothing else.
/// </para>
/// <para>
/// The graph is copied when the server starts; later changes to it are not shown. Dispose the server to stop it.
/// </para>
/// </remarks>
public sealed class GraphViewServer : IAsyncDisposable
{
    private const int MaxRequestHeadBytes = 16 * 1024;
    private static readonly TimeSpan NetworkTimeout = TimeSpan.FromSeconds(30);

    private readonly TcpListener _listener;
    private readonly GraphViewRequestHandler _handler;
    private readonly CancellationTokenSource _stopping = new();
    private readonly Task _accepting;

    private GraphViewServer(string html, IRouteSource routes)
    {
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        var host = string.Create(CultureInfo.InvariantCulture, $"127.0.0.1:{port}");
        _handler = new GraphViewRequestHandler(html, token, routes, host);
        Url = new Uri($"http://{host}/{token}/");
        _accepting = AcceptAsync(_stopping.Token);
    }

    /// <summary>Gets the address of the page, including its secret path segment.</summary>
    public Uri Url { get; }

    /// <summary>
    /// Starts serving the page of a directed graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">Labels, weights and renderer; <see langword="null"/> for defaults.</param>
    /// <returns>The running server.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An edge weight is not finite.</exception>
    public static GraphViewServer Start<TVertex, TEdge>(
        IReadOnlyDirectedGraph<TVertex, TEdge> graph,
        GraphViewOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        options ??= new();
        return Start(ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: true, options), options);
    }

    /// <summary>
    /// Starts serving the page of an undirected graph.
    /// </summary>
    /// <typeparam name="TVertex">The vertex type.</typeparam>
    /// <typeparam name="TEdge">The edge type.</typeparam>
    /// <param name="graph">The graph.</param>
    /// <param name="options">Labels, weights and renderer; <see langword="null"/> for defaults.</param>
    /// <returns>The running server.</returns>
    /// <exception cref="ArgumentOutOfRangeException">An edge weight is not finite.</exception>
    public static GraphViewServer Start<TVertex, TEdge>(
        IReadOnlyUndirectedGraph<TVertex, TEdge> graph,
        GraphViewOptions<TVertex, TEdge>? options = null)
        where TVertex : notnull
        where TEdge : IEdge<TVertex>
    {
        ArgumentNullException.ThrowIfNull(graph);
        options ??= new();
        return Start(ViewModelBuilder.Index(graph.Vertices, graph.Edges, graph.VertexComparer, directed: false, options), options);
    }

    private static GraphViewServer Start<TVertex, TEdge>(IndexedGraph<TVertex> indexed, GraphViewOptions<TVertex, TEdge> options)
        where TVertex : notnull
        where TEdge : IEdge<TVertex> =>
        new(GraphView.Render(ViewModelBuilder.Build(indexed, options, live: true), options.Title), new LiveRouteSource<TVertex>(indexed));

    /// <summary>Stops listening and closes the server.</summary>
    /// <returns>A task that completes when the server has stopped accepting connections.</returns>
    public async ValueTask DisposeAsync()
    {
        if (_stopping.IsCancellationRequested)
        {
            return;
        }

        await _stopping.CancelAsync().ConfigureAwait(false);
        _listener.Stop();
        await _accepting.ConfigureAwait(false);
        _stopping.Dispose();
    }

    private async Task AcceptAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException) when (!cancellationToken.IsCancellationRequested)
            {
                continue; // a connection that failed before it was accepted; keep listening
            }
            catch (SocketException)
            {
                return;
            }

            _ = ServeAsync(client, cancellationToken);
        }
    }

    private async Task ServeAsync(TcpClient client, CancellationToken stopping)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                string? head;
                // The timeouts bound the network only: a slow client cannot hold a connection, while a large graph may
                // take as long as its shortest-path search needs.
                using (var reading = CancellationTokenSource.CreateLinkedTokenSource(stopping))
                {
                    reading.CancelAfter(NetworkTimeout);
                    head = await ReadHeadAsync(stream, reading.Token).ConfigureAwait(false);
                }

                if (head is null)
                {
                    return;
                }

                var request = GraphViewRequest.Parse(head);
                var response = request is null ? GraphViewResponse.Text(400, "Malformed request.") : Handle(request);
                using var writing = CancellationTokenSource.CreateLinkedTokenSource(stopping);
                writing.CancelAfter(NetworkTimeout);
                await WriteAsync(stream, response, includeBody: request?.Method != "HEAD", writing.Token).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
            {
                // The browser went away, the request was too slow, or the server is stopping: nothing to answer.
            }
        }
    }

    private GraphViewResponse Handle(GraphViewRequest request)
    {
        try
        {
            return _handler.Handle(request);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or OverflowException)
        {
            // The page shows the reason instead of reporting that the server has stopped.
            return GraphViewResponse.Text(500, $"The route could not be computed: {exception.Message}");
        }
    }

    /// <summary>Reads up to the blank line that ends the request head; <see langword="null"/> if the client closes first.</summary>
    private static async Task<string?> ReadHeadAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaxRequestHeadBytes];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                return null;
            }

            var searchFrom = Math.Max(0, length - 3);
            length += read;
            var end = buffer.AsSpan(searchFrom, length - searchFrom).IndexOf("\r\n\r\n"u8);
            if (end >= 0)
            {
                return Encoding.Latin1.GetString(buffer, 0, searchFrom + end);
            }
        }

        return string.Empty; // too long: Parse rejects it
    }

    private static async Task WriteAsync(NetworkStream stream, GraphViewResponse response, bool includeBody, CancellationToken cancellationToken)
    {
        var head = new StringBuilder()
            .Append(CultureInfo.InvariantCulture, $"HTTP/1.1 {response.StatusCode} {ReasonPhrase(response.StatusCode)}\r\n")
            .Append(CultureInfo.InvariantCulture, $"Content-Type: {response.ContentType}\r\n")
            .Append(CultureInfo.InvariantCulture, $"Content-Length: {response.Body.Length}\r\n")
            .Append("Cache-Control: no-store\r\n")
            .Append("X-Content-Type-Options: nosniff\r\n")
            .Append("Referrer-Policy: no-referrer\r\n")
            .Append("Connection: close\r\n");
        if (response.Location is not null)
        {
            head.Append(CultureInfo.InvariantCulture, $"Location: {response.Location}\r\n");
        }

        head.Append("\r\n");
        await stream.WriteAsync(Encoding.Latin1.GetBytes(head.ToString()), cancellationToken).ConfigureAwait(false);
        if (includeBody)
        {
            await stream.WriteAsync(response.Body, cancellationToken).ConfigureAwait(false);
        }
    }

    private static string ReasonPhrase(int statusCode) => statusCode switch
    {
        200 => "OK",
        308 => "Permanent Redirect",
        400 => "Bad Request",
        404 => "Not Found",
        405 => "Method Not Allowed",
        500 => "Internal Server Error",
        _ => "Error",
    };
}
