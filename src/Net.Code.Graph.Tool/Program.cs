namespace Net.Code.Graph.Tool;

internal static class Program
{
    private static async Task<int> Main(string[] args) =>
        await GraphCli.RunAsync(args).ConfigureAwait(false);
}
