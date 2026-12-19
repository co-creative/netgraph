using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        /// <summary>
        /// Prints the JSON schema of a command's payload, or with <paramref name="list"/> (or no command) the names that
        /// have one.
        /// </summary>
        public int Schema(Invocation invocation, string name, bool list, IReadOnlyList<string> names) =>
            ExecuteCommon(invocation, () =>
            {
                if (list || name.Length == 0)
                {
                    if (invocation.Json)
                    {
                        WriteJson(invocation, new SchemaPayload { Commands = names });
                    }
                    else
                    {
                        foreach (var each in names)
                        {
                            _console.WriteLine(each);
                        }
                    }

                    return ExitCodes.Success;
                }

                if (!names.Contains(name, StringComparer.Ordinal))
                {
                    throw CliException.Usage($"No command '{name}' has a JSON schema.", CliHints.SchemaList);
                }

                var schema = CliSchemas.Generate(name);
                if (invocation.Json)
                {
                    WriteJson(invocation, new SchemaPayload { Name = name, Schema = schema });
                }
                else
                {
                    _console.WriteLine(CliSchemas.ToText(schema));
                }

                return ExitCodes.Success;
            });
    }
}
