using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>
/// The <c>graph mcp</c> server on in-memory streams, with an SDK client connected to it. Every line the server writes
/// is kept, so that a test can check that it wrote nothing but protocol messages.
/// </summary>
internal sealed class InMemoryMcp : IAsyncDisposable
{
    private readonly Pipe _toServer = new();
    private readonly Pipe _fromServer = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly LineClientTransport _transport;
    private readonly Task _server;

    private InMemoryMcp(GraphMcpOptions options)
    {
        _server = GraphMcpServer.RunAsync(_toServer.Reader.AsStream(), _fromServer.Writer.AsStream(), options, new FakeProcessRunner(), _stop.Token);
        _transport = new LineClientTransport(_toServer.Writer.AsStream(), _fromServer.Reader.AsStream());
    }

    public McpClient Client { get; private set; } = null!;

    /// <summary>Every line the server wrote to its output.</summary>
    public IReadOnlyList<string> ServerLines => _transport.Lines;

    public static async Task<InMemoryMcp> StartAsync(GraphMcpOptions options)
    {
        var mcp = new InMemoryMcp(options);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        mcp.Client = await McpClient.CreateAsync(mcp._transport, cancellationToken: timeout.Token).ConfigureAwait(false);
        return mcp;
    }

    /// <summary>Closes the server's input, as a host does, and waits for the server to stop on its own.</summary>
    public async Task CloseInputAsync()
    {
        await _toServer.Writer.CompleteAsync().ConfigureAwait(false);
        await _server.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync().ConfigureAwait(false);
        await _stop.CancelAsync().ConfigureAwait(false);
        try
        {
            await _server.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }

        _stop.Dispose();
    }

    /// <summary>Newline-delimited JSON-RPC over a pair of streams, as the stdio transport speaks it.</summary>
    private sealed class LineClientTransport(Stream toServer, Stream fromServer) : IClientTransport
    {
        private readonly List<string> _lines = [];

        public string Name => "in-memory";

        public IReadOnlyList<string> Lines
        {
            get
            {
                lock (_lines)
                {
                    return [.. _lines];
                }
            }
        }

        public Task<ITransport> ConnectAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<ITransport>(new Session(this, toServer, fromServer));

        private sealed class Session : ITransport
        {
            private readonly LineClientTransport _owner;
            private readonly StreamWriter _writer;
            private readonly StreamReader _reader;
            private readonly Channel<JsonRpcMessage> _messages = Channel.CreateUnbounded<JsonRpcMessage>();
            private readonly SemaphoreSlim _sending = new(1, 1);
            private readonly Task _reading;

            public Session(LineClientTransport owner, Stream toServer, Stream fromServer)
            {
                _owner = owner;
                _writer = new StreamWriter(toServer, new UTF8Encoding(false)) { AutoFlush = true };
                _reader = new StreamReader(fromServer, Encoding.UTF8);
                _reading = Task.Run(ReadAsync);
            }

            public string? SessionId => null;

            public ChannelReader<JsonRpcMessage> MessageReader => _messages.Reader;

            public async Task SendMessageAsync(JsonRpcMessage message, CancellationToken cancellationToken = default)
            {
                var line = JsonSerializer.Serialize(message, McpJsonUtilities.DefaultOptions.GetTypeInfo(typeof(JsonRpcMessage)));
                await _sending.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    await _writer.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    _sending.Release();
                }
            }

            public async ValueTask DisposeAsync()
            {
                _messages.Writer.TryComplete();
                await _writer.DisposeAsync().ConfigureAwait(false);
                await _reading.ConfigureAwait(false);
                _sending.Dispose();
            }

            private async Task ReadAsync()
            {
                try
                {
                    while (await _reader.ReadLineAsync().ConfigureAwait(false) is { } line)
                    {
                        lock (_owner._lines)
                        {
                            _owner._lines.Add(line);
                        }

                        if (JsonSerializer.Deserialize(line, McpJsonUtilities.DefaultOptions.GetTypeInfo(typeof(JsonRpcMessage))) is JsonRpcMessage message)
                        {
                            await _messages.Writer.WriteAsync(message).ConfigureAwait(false);
                        }
                    }
                }
                catch (Exception exception) when (exception is IOException or ObjectDisposedException or ChannelClosedException or JsonException)
                {
                }
                finally
                {
                    _messages.Writer.TryComplete();
                }
            }
        }
    }
}
