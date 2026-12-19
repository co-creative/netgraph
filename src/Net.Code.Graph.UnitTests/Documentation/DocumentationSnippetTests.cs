extern alias PlaygroundApp;

using System.Reflection;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Syntax;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Net.Code.Graph.UnitTests.Documentation;

/// <summary>
/// Compiles every C# example in the documentation as a program of its own, against the library as it is now. When
/// a line such as <c>Console.WriteLine(path); // A -> B (cost 2)</c> states what it prints, the program is also run
/// and must print exactly that, in the invariant culture. A block marked <c>```csharp fragment</c> is skipped: it continues an earlier block.
/// </summary>
[Collection(ConsoleCollection.Name)]
public sealed partial class DocumentationSnippetTests
{
    private static readonly string Docs = FindDocs();

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    private static readonly Lazy<MetadataReference[]> References = new(() =>
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        Assembly[] library =
        [
            typeof(Graph).Assembly,
            typeof(Net.Code.Graph.Msagl.MsaglLayout).Assembly,
            typeof(Microsoft.Msagl.Core.Layout.GeometryGraph).Assembly,
            typeof(Net.Code.Graph.Visualization.GraphView).Assembly,
        ];
        return [.. platform.Concat(library.Select(assembly => assembly.Location)).Distinct(StringComparer.OrdinalIgnoreCase).Select(path => MetadataReference.CreateFromFile(path))];
    });

    private const string ImplicitUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Threading.Tasks;
        """;

    public static TheoryData<string> Pages()
    {
        var data = new TheoryData<string>();
        foreach (var page in Directory.EnumerateFiles(Docs, "*.md", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Docs, path).Replace('\\', '/'))
            .Where(path => File.ReadAllText(Path.Combine(Docs, path)).Contains("```csharp", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal))
        {
            data.Add(page);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void Every_CSharp_example_compiles_and_prints_what_it_says(string page)
    {
        var markdown = File.ReadAllText(Path.Combine(Docs, page));
        var document = Markdown.Parse(markdown, new MarkdownPipelineBuilder().UseYamlFrontMatter().Build());
        var problems = new List<string>();
        foreach (var block in document.Descendants<FencedCodeBlock>())
        {
            if (block.Info is not ("csharp" or "cs") || (block.Arguments ?? string.Empty).Contains("fragment", StringComparison.Ordinal))
            {
                continue;
            }

            var code = block.Lines.ToString();
            var where = $"{page}:{block.Line + 1}";
            var (image, errors) = Compile(code);
            if (errors.Count > 0)
            {
                problems.Add($"{where} does not compile:{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", errors.Take(5))}");
                continue;
            }

            var expected = code.ReplaceLineEndings("\n").Split('\n')
                .Select(line => PrintsComment().Match(line))
                .Where(match => match.Success)
                .Select(match => match.Groups["output"].Value.Trim())
                .ToList();
            if (expected.Count == 0)
            {
                continue;
            }

            var actual = Run(image!);
            if (!actual.SequenceEqual(expected))
            {
                problems.Add($"{where} prints{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", actual)}{Environment.NewLine}but its comments say{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", expected)}");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine + Environment.NewLine, problems));
    }

    [Fact]
    public void Every_program_the_playground_writes_compiles_and_runs()
    {
        var problems = new List<string>();
        foreach (var name in PlaygroundApp::Net.Code.Graph.Playground.Samples.Names)
        {
            var graph = PlaygroundApp::Net.Code.Graph.Playground.GraphPlayground.Load(PlaygroundApp::Net.Code.Graph.Playground.Samples.Read(name));
            foreach (var analysis in PlaygroundApp::Net.Code.Graph.Playground.Analyses.All)
            {
                var code = PlaygroundApp::Net.Code.Graph.Playground.Analyses.Run(analysis, graph, null, null).CSharp;
                if (code.Length == 0)
                {
                    continue;
                }

                var (image, errors) = Compile(code);
                if (errors.Count > 0)
                {
                    problems.Add($"{name}/{analysis.Key} does not compile:{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", errors.Take(3))}");
                }
                else if (Run(image!) is [""])
                {
                    problems.Add($"{name}/{analysis.Key} prints nothing.");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    /// <summary>Graphs on which the playground's advisor chooses an algorithm that no sample leads it to.</summary>
    [Theory]
    [InlineData("path", "digraph G { A -> B [weight=2]; B -> C [weight=-1]; }")]
    [InlineData("path", "digraph G { A -> B [weight=1]; B -> A [weight=-2]; B -> C [weight=1]; }")]
    [InlineData("tree", "graph G { A -- B [weight=1]; A -- C [weight=2]; B -- C [weight=3]; A -- B [weight=4]; B -- C [weight=1]; A -- C [weight=1]; }")]
    [InlineData("matching", "graph G { U1 -- V1; U1 -- V2; U2 -- V1; }")]
    public void The_programs_of_the_advisors_other_choices_compile_and_run(string key, string text)
    {
        var graph = PlaygroundApp::Net.Code.Graph.Playground.GraphPlayground.Load(text);
        var analysis = PlaygroundApp::Net.Code.Graph.Playground.Analyses.Find(key)!;

        var code = PlaygroundApp::Net.Code.Graph.Playground.Analyses.Run(analysis, graph, null, null).CSharp;

        var (image, errors) = Compile(code);
        Assert.Empty(errors);
        Assert.NotEqual([""], Run(image!));
    }

    /// <summary>Compiles a complete program with the library and the implicit usings of a console project.</summary>
    internal static (byte[]? Image, IReadOnlyList<Diagnostic> Errors) Compile(string code)
    {
        var compilation = CSharpCompilation.Create(
            "Snippet" + Guid.NewGuid().ToString("N"),
            [CSharpSyntaxTree.ParseText(code, ParseOptions), CSharpSyntaxTree.ParseText(ImplicitUsings, ParseOptions)],
            References.Value,
            new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));
        using var image = new MemoryStream();
        var emitted = compilation.Emit(image);
        var errors = emitted.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToList();
        return (errors.Count == 0 ? image.ToArray() : null, errors);
    }

    /// <summary>Runs a compiled program and returns the lines it printed, in the invariant culture.</summary>
    internal static List<string> Run(byte[] image)
    {
        var entry = Assembly.Load(image).EntryPoint!;
        var original = Console.Out;
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        using var output = new StringWriter();
        Console.SetOut(output);
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        try
        {
            entry.Invoke(null, entry.GetParameters().Length == 0 ? null : [Array.Empty<string>()]);
        }
        finally
        {
            Console.SetOut(original);
            System.Globalization.CultureInfo.CurrentCulture = culture;
        }

        return [.. output.ToString().ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Select(line => line.Trim())];
    }

    private static string FindDocs()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var docs = Path.Combine(folder.FullName, "docs");
            if (File.Exists(Path.Combine(docs, "site.json")))
            {
                return docs;
            }
        }

        throw new DirectoryNotFoundException("The docs folder was not found above the test output folder.");
    }

    [GeneratedRegex(@"^\s*Console\.WriteLine\(.*\);\s*//\s*(?<output>.+)$")]
    private static partial Regex PrintsComment();
}

/// <summary>Tests that redirect the console run one at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConsoleCollection
{
    public const string Name = "Console";
}
