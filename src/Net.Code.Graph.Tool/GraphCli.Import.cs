using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Import;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        /// <summary>
        /// Imports a .NET solution or project and writes its reference graph to <paramref name="output"/>, or to standard
        /// output; the warnings go to standard error, or with <c>--json</c> into the payload.
        /// </summary>
        public int ImportDotnet(Invocation invocation, string path, bool packages, string to, string? output, string? verticesOutput) =>
            ExecuteCommon(invocation, () =>
            {
                var target = ParseFormat(to, "--to");
                if (verticesOutput is not null && target.Format != GraphFormat.EdgeList)
                {
                    throw CliException.Usage("'--vertices-output' writes the vertex table of an edge list; add '--to edge-list'.");
                }

                var input = Path.GetFullPath(path);
                if (!DotnetGraphReader.IsSupported(input))
                {
                    throw CliException.Usage($"'{path}' is not a .sln, .slnx, .csproj, .fsproj or .vbproj file.");
                }

                if (!File.Exists(input))
                {
                    throw CliException.Usage($"Input file was not found: {input}");
                }

                var import = DotnetGraphReader.Read(input, packages);
                var text = GraphWriter.Write(import.Graph, target.Format);
                if (verticesOutput is not null)
                {
                    WriteTextFile(verticesOutput, GraphWriter.WriteVertexTable(import.Graph));
                }
                else if (target.Format == GraphFormat.EdgeList && EdgeListLoss(import.Graph) is { } loss)
                {
                    _console.WriteErrorLine(loss);
                }

                string? outputPath = null;
                if (output is not null)
                {
                    WriteTextFile(output, text);
                    outputPath = Path.GetFullPath(output);
                }

                if (invocation.Json)
                {
                    WriteJson(invocation, new ImportDotnetPayload
                    {
                        Format = target.Name,
                        Text = text,
                        VertexCount = import.Graph.VertexCount,
                        EdgeCount = import.Graph.EdgeCount,
                        ProjectCount = import.ProjectCount,
                        PackageCount = import.PackageCount,
                        OutputPath = outputPath,
                        Warnings = import.Warnings,
                    });
                    return ExitCodes.Success;
                }

                foreach (var warning in import.Warnings)
                {
                    _console.WriteErrorLine($"warning: {warning.File}: {warning.Message}");
                }

                _console.WriteLine(outputPath is null ? text.TrimEnd() : $"Wrote '{outputPath}'.");
                return ExitCodes.Success;
            });
    }
}
