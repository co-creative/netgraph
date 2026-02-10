namespace Net.Code.Graph.Tool.Infrastructure;

internal sealed record ProcessRunResult(
    int ExitCode,
    string StandardOutput,
    string StandardError);
