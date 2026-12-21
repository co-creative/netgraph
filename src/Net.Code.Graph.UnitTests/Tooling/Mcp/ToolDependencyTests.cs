using System.Text.Json;

namespace Net.Code.Graph.UnitTests.Tooling.Mcp;

/// <summary>
/// The MCP SDK the tool takes on: <c>ModelContextProtocol.Core</c> 2.5.0, pinned, with only the two
/// <c>Microsoft.Extensions</c> abstractions under it; no Generic Host and no native code anywhere under the tool.
/// </summary>
public sealed class ToolDependencyTests
{
    [Test]
    public async Task The_tool_depends_on_the_pinned_sdk_core_without_a_host()
    {
        var (libraries, dependencies) = Dependencies();

        var closure = Closure(dependencies, Key(libraries, "Net.Code.Graph.Tool"));

        await Assert.That(closure).Contains("ModelContextProtocol.Core/2.5.0");
        await Assert.That(closure).DoesNotContain(library => library.StartsWith("ModelContextProtocol/", StringComparison.Ordinal));
        await Assert.That(closure).DoesNotContain(library => library.Contains("Hosting", StringComparison.Ordinal));
        // The framework may provide the logging abstractions, which then leave the list.
        await Assert.That(dependencies["ModelContextProtocol.Core/2.5.0"].Select(dependency => dependency.Split('/')[0]).ToHashSet().IsSubsetOf(["Microsoft.Extensions.AI.Abstractions", "Microsoft.Extensions.Logging.Abstractions"])).IsTrue();
    }

    [Test]
    public async Task Nothing_under_the_tool_ships_native_code()
    {
        var (libraries, dependencies) = Dependencies();
        using var deps = JsonDocument.Parse(File.ReadAllText(DepsFile()));
        var target = deps.RootElement.GetProperty("targets").EnumerateObject().First().Value;

        var closure = Closure(dependencies, Key(libraries, "Net.Code.Graph.Tool"));

        foreach (var library in closure)
        {
            var entry = target.GetProperty(library);
            await Assert.That(entry.TryGetProperty("native", out _)).IsFalse().Because($"{library} ships native code.");
            await Assert.That(entry.TryGetProperty("runtimeTargets", out _)).IsFalse().Because($"{library} ships runtime-specific assets.");
        }
    }

    private static string DepsFile() => Path.Combine(AppContext.BaseDirectory, "Net.Code.Graph.UnitTests.deps.json");

    private static (IReadOnlyList<string> Libraries, Dictionary<string, List<string>> Dependencies) Dependencies()
    {
        using var deps = JsonDocument.Parse(File.ReadAllText(DepsFile()));
        var target = deps.RootElement.GetProperty("targets").EnumerateObject().First().Value;
        var dependencies = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var library in target.EnumerateObject())
        {
            dependencies[library.Name] = library.Value.TryGetProperty("dependencies", out var list)
                ? [.. list.EnumerateObject().Select(dependency => $"{dependency.Name}/{dependency.Value.GetString()}")]
                : [];
        }

        return ([.. dependencies.Keys], dependencies);
    }

    private static string Key(IReadOnlyList<string> libraries, string name) =>
        libraries.Single(library => library.StartsWith(name + "/", StringComparison.Ordinal));

    private static HashSet<string> Closure(Dictionary<string, List<string>> dependencies, string start)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>([start]);
        while (pending.TryPop(out var library))
        {
            if (seen.Add(library) && dependencies.TryGetValue(library, out var next))
            {
                foreach (var dependency in next.Where(dependencies.ContainsKey))
                {
                    pending.Push(dependency);
                }
            }
        }

        return seen;
    }
}
