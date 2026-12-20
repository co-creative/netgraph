using System.Globalization;
using Net.Code.Graph.Tool.Mcp;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        /// <summary>
        /// <c>graph mcp</c>: checks the options, then serves MCP over the process's standard input and output. Only
        /// protocol messages go to standard output; the one line of startup information goes to standard error.
        /// </summary>
        public Task<int> ServeMcpAsync(string root, bool allowWrite, int maxVertices, double timeoutSeconds, CancellationToken cancellationToken) =>
            ExecuteCommonAsync(new Invocation("mcp", Json: false, new InputOptions(null, false, null)), async () =>
            {
                if (maxVertices <= 0)
                {
                    throw CliException.Usage("--max-vertices must be a positive number.");
                }

                if (!(timeoutSeconds > 0) || double.IsInfinity(timeoutSeconds))
                {
                    throw CliException.Usage("--timeout must be a positive number of seconds.");
                }

                if (!Directory.Exists(root))
                {
                    throw CliException.Usage($"The root directory was not found: {Path.GetFullPath(root)}");
                }

                var options = new GraphMcpOptions(Path.GetFullPath(root), allowWrite, maxVertices, TimeSpan.FromSeconds(timeoutSeconds));
                _console.WriteErrorLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"graph mcp: serving on standard input and output; root '{options.Root}', writing {(allowWrite ? "allowed" : "off")}, at most {maxVertices} vertices and {timeoutSeconds} s per call."));
                await GraphMcpServer.RunAsync(Console.OpenStandardInput(), Console.OpenStandardOutput(), options, _processRunner, cancellationToken).ConfigureAwait(false);
                return ExitCodes.Success;
            });
    }
}
