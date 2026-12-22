using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>The vertex limit, the time limit and the client's cancellation.</summary>
public sealed class McpLimitsTests : IDisposable
{
    private readonly TempDirectory _root = new();

    public void Dispose() => _root.Dispose();

    [Test]
    public async Task A_graph_over_the_vertex_limit_is_refused_before_any_algorithm_runs()
    {
        var ran = false;
        var tools = new GraphMcpTools(McpTestSupport.Options(_root.Path, maxVertices: 2), new FakeProcessRunner())
        {
            BeforeRun = _ =>
            {
                ran = true;
                return Task.CompletedTask;
            },
        };

        var result = await tools.CallAsync("run", """{ "algorithm": "pagerank", "graph": "digraph { a -> b; b -> c }" }""");

        await Assert.That(result.IsError).IsTrue();
        await Assert.That(result.Payload()["error"]!["message"]!.GetValue<string>()).IsEqualTo("The graph has 3 vertices, more than the server allows (2).");
        await Assert.That(ran).IsFalse();
    }

    [Test]
    public async Task A_generator_asked_for_more_vertices_than_the_limit_is_refused()
    {
        var tools = new GraphMcpTools(McpTestSupport.Options(_root.Path, maxVertices: 10), new FakeProcessRunner());

        var result = await tools.CallAsync("generate", """{ "kind": "grid", "options": { "rows": 4, "columns": 4 } }""");

        await Assert.That(result.IsError).IsTrue();
        await Assert.That(result.Payload()["error"]!["message"]!.GetValue<string>()).Contains("16 vertices");
    }

    [Test]
    public async Task A_call_that_runs_past_the_time_limit_returns_a_runtime_error_naming_the_limit()
    {
        var tools = new GraphMcpTools(McpTestSupport.Options(_root.Path, timeout: TimeSpan.FromMilliseconds(200)), new FakeProcessRunner())
        {
            // Like an algorithm that takes no token: it ignores the cancellation.
            BeforeRun = _ => Task.Delay(TimeSpan.FromSeconds(10), CancellationToken.None),
        };

        var result = await tools.CallAsync("run", """{ "algorithm": "pagerank", "graph": "digraph { a -> b }" }""");

        var error = result.Payload()["error"]!;
        await Assert.That(result.IsError).IsTrue();
        await Assert.That(error["code"]!.GetValue<string>()).IsEqualTo("runtime-error");
        await Assert.That(error["message"]!.GetValue<string>()).IsEqualTo("The call ran longer than the time limit of 0.2 seconds.");
        await Assert.That(result.Payload()["command"]!.GetValue<string>()).IsEqualTo("run pagerank");
    }

    [Test]
    public async Task The_time_limit_cancels_the_commands_token()
    {
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tools = new GraphMcpTools(McpTestSupport.Options(_root.Path, timeout: TimeSpan.FromMilliseconds(200)), new FakeProcessRunner())
        {
            BeforeRun = async token =>
            {
                // Not with token.Register: the delay ends first, and leaving the method can remove a callback that has not run.
                try
                {
                    await Task.Delay(Timeout.Infinite, token);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    cancelled.TrySetResult();
                    throw;
                }
            },
        };

        var result = await tools.CallAsync("inspect", """{ "graph": "digraph { a -> b }" }""");

        await Assert.That(result.IsError).IsTrue();
        await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Test]
    public async Task Cancellation_by_the_client_cancels_the_call()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tools = new GraphMcpTools(McpTestSupport.Options(_root.Path), new FakeProcessRunner())
        {
            BeforeRun = async token =>
            {
                started.TrySetResult();
                await Task.Delay(Timeout.Infinite, token);
            },
        };
        using var client = new CancellationTokenSource();

        var call = tools.CallAsync("inspect", """{ "graph": "digraph { a -> b }" }""", client.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await client.CancelAsync();

        await Assert.That(() => call).Throws<OperationCanceledException>();
    }
}
