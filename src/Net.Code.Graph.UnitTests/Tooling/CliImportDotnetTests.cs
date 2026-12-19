using System.Text.Json;
using System.Text.Json.Nodes;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool;

namespace Net.Code.Graph.UnitTests.Tooling;

/// <summary>
/// <c>graph import dotnet</c>: solutions and projects read as XML into a project (and package) reference graph.
/// </summary>
public sealed class CliImportDotnetTests
{
    private const string Library = """<Project Sdk="Microsoft.NET.Sdk"></Project>""";

    /// <summary>A small solution: an app that references a library, which references a core library, and its tests.</summary>
    private static TempDirectory Shop()
    {
        var temp = new TempDirectory();
        temp.WriteFile("Directory.Build.props", "<Project><PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup></Project>");
        temp.WriteFile("Directory.Packages.props", """
            <Project>
              <ItemGroup>
                <PackageVersion Include="System.CommandLine" Version="3.0.0" />
              </ItemGroup>
            </Project>
            """);
        temp.WriteFile("src/App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><OutputType>Exe</OutputType><IsPackable>false</IsPackable></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Lib\Lib.csproj" />
                <PackageReference Include="System.CommandLine" />
                <PackageReference Include="Serilog" Version="4.1.0" />
              </ItemGroup>
            </Project>
            """);
        temp.WriteFile("src/Lib/Lib.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFrameworks>net10.0;net11.0</TargetFrameworks></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../Core/Core.csproj" />
                <PackageReference Include="Mystery" />
              </ItemGroup>
            </Project>
            """);
        temp.WriteFile("src/Core/Core.csproj", Library);
        temp.WriteFile("tests/App.Tests/App.Tests.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
                <ProjectReference Include="..\..\src\App\App.csproj" />
              </ItemGroup>
            </Project>
            """);
        temp.WriteFile("Unrelated/Unrelated.csproj", Library);
        temp.WriteFile("Shop.slnx", """
            <Solution>
              <Folder Name="/src/">
                <Project Path="src/App/App.csproj" />
                <Project Path="src/Lib/Lib.csproj" />
                <Project Path="src/Core/Core.csproj" />
              </Folder>
              <Project Path="tests/App.Tests/App.Tests.csproj" />
            </Solution>
            """);
        return temp;
    }

    [Fact]
    public async Task A_slnx_becomes_a_project_reference_graph()
    {
        using var temp = Shop();

        var (exitCode, payload, graph, _) = await ImportAsync($"import dotnet {temp.GetPath("Shop.slnx")}");

        Assert.Equal(0, exitCode);
        Assert.True(graph.IsDirected);
        Assert.Equal(["App", "Lib", "Core", "App.Tests"], graph.Vertices);
        Assert.Equal(["App->Lib", "Lib->Core", "App.Tests->App"], Edges(graph));
        Assert.All(graph.Edges, edge => Assert.Equal("project", edge.Attributes["kind"]));
        var app = graph.VertexAttributes["App"];
        Assert.Equal("src/App/App.csproj", app["path"]);
        Assert.Equal("net11.0", app["targetFrameworks"]);
        Assert.Equal("Exe", app["outputType"]);
        Assert.Equal("false", app["isPackable"]);
        Assert.Equal("false", app["isTest"]);
        Assert.Equal("net10.0;net11.0", graph.VertexAttributes["Lib"]["targetFrameworks"]);
        Assert.Equal("Library", graph.VertexAttributes["Core"]["outputType"]);
        Assert.Equal("true", graph.VertexAttributes["Core"]["isPackable"]);
        Assert.Equal("true", graph.VertexAttributes["App.Tests"]["isTest"]);
        Assert.Equal(4, payload.GetProperty("projectCount").GetInt32());
        Assert.Equal(0, payload.GetProperty("packageCount").GetInt32());
        Assert.Equal(0, payload.GetProperty("warnings").GetArrayLength());
    }

    [Fact]
    public async Task A_sln_lists_its_projects_and_skips_solution_folders()
    {
        using var temp = Shop();
        var sln = temp.WriteFile("Shop.sln", """
            Microsoft Visual Studio Solution File, Format Version 12.00
            Project("{2150E333-8FDC-42A3-9474-1A3956D46DE8}") = "src", "src", "{11111111-1111-1111-1111-111111111111}"
            EndProject
            Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "Core", "src\Core\Core.csproj", "{22222222-2222-2222-2222-222222222222}"
            EndProject
            Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "App", "src\App\App.csproj", "{33333333-3333-3333-3333-333333333333}"
            EndProject
            Global
            EndGlobal
            """);

        var (exitCode, _, graph, _) = await ImportAsync($"import dotnet {sln}");

        Assert.Equal(0, exitCode);
        Assert.Equal(["Core", "App", "Lib"], graph.Vertices);
        Assert.Equal(["App->Lib", "Lib->Core"], Edges(graph));
    }

    [Fact]
    public async Task A_project_brings_the_projects_it_reaches()
    {
        using var temp = Shop();

        var (exitCode, _, graph, _) = await ImportAsync($"import dotnet {temp.GetPath("src/App/App.csproj")}");

        Assert.Equal(0, exitCode);
        Assert.Equal(["App", "Lib", "Core"], graph.Vertices);
        Assert.Equal("App.csproj", graph.VertexAttributes["App"]["path"]);
        Assert.Equal("../Lib/Lib.csproj", graph.VertexAttributes["Lib"]["path"]);
    }

    [Fact]
    public async Task Projects_with_the_same_name_are_named_by_their_path()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("a/Common/Common.csproj", Library);
        temp.WriteFile("b/Common/Common.fsproj", Library);
        temp.WriteFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <ProjectReference Include="..\a\Common\Common.csproj" />
                <ProjectReference Include="..\b\Common\Common.fsproj" />
              </ItemGroup>
            </Project>
            """);

        var (exitCode, _, graph, _) = await ImportAsync($"import dotnet {temp.GetPath("App/App.csproj")}");

        Assert.Equal(0, exitCode);
        Assert.Equal(["App", "../a/Common/Common.csproj", "../b/Common/Common.fsproj"], graph.Vertices);
    }

    [Fact]
    public async Task Packages_add_package_vertices_with_central_versions()
    {
        using var temp = Shop();

        var (exitCode, payload, graph, _) = await ImportAsync($"import dotnet {temp.GetPath("Shop.slnx")} --packages");

        Assert.Equal(0, exitCode);
        var commandLine = graph.Edges.Single(edge => edge.Source == "App" && edge.Target == "System.CommandLine");
        Assert.Equal("package", commandLine.Attributes["kind"]);
        Assert.Equal("3.0.0", commandLine.Attributes["version"]);
        Assert.Equal("4.1.0", graph.Edges.Single(edge => edge.Target == "Serilog").Attributes["version"]);
        Assert.Equal("unknown", graph.Edges.Single(edge => edge.Target == "Mystery").Attributes["version"]);
        Assert.Equal("package", graph.VertexAttributes["System.CommandLine"]["kind"]);
        Assert.Equal("3.0.0", graph.VertexAttributes["System.CommandLine"]["version"]);
        Assert.Equal(4, payload.GetProperty("packageCount").GetInt32());
        Assert.Equal(["App", "Lib", "Core", "App.Tests"], graph.Vertices.Take(4));
    }

    [Fact]
    public async Task An_unresolved_property_keeps_the_reference_as_a_missing_vertex_and_warns()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <ProjectReference Include="$(SharedRoot)\Shared\Shared.csproj" />
              </ItemGroup>
            </Project>
            """);

        var (exitCode, payload, graph, console) = await ImportAsync($"import dotnet {temp.GetPath("App/App.csproj")}");

        Assert.Equal(0, exitCode);
        Assert.Equal(["App->Shared"], Edges(graph));
        Assert.Equal("true", graph.VertexAttributes["Shared"]["missing"]);
        var warning = Assert.Single(payload.GetProperty("warnings").EnumerateArray());
        Assert.Equal("App.csproj", warning.GetProperty("file").GetString());
        Assert.Contains("$(SharedRoot)", warning.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Contains("ProjectReference", warning.GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Empty(console.ErrorLines);
    }

    [Fact]
    public async Task A_property_from_directory_build_props_resolves_a_reference()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("Directory.Build.props", "<Project><PropertyGroup><SharedRoot>$(MSBuildThisFileDirectory)shared</SharedRoot></PropertyGroup></Project>");
        temp.WriteFile("shared/Shared/Shared.csproj", Library);
        temp.WriteFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <ProjectReference Include="$(SharedRoot)\Shared\Shared.csproj" />
              </ItemGroup>
            </Project>
            """);

        var (exitCode, payload, graph, _) = await ImportAsync($"import dotnet {temp.GetPath("App/App.csproj")}");

        Assert.Equal(0, exitCode);
        Assert.Equal("../shared/Shared/Shared.csproj", graph.VertexAttributes["Shared"]["path"]);
        Assert.False(graph.VertexAttributes["Shared"].ContainsKey("missing"));
        Assert.Equal(0, payload.GetProperty("warnings").GetArrayLength());
    }

    [Fact]
    public async Task A_missing_project_is_a_missing_vertex_and_a_warning()
    {
        using var temp = Shop();
        File.Delete(temp.GetPath("src/Core/Core.csproj"));

        var (exitCode, payload, graph, _) = await ImportAsync($"import dotnet {temp.GetPath("Shop.slnx")}");

        Assert.Equal(0, exitCode);
        Assert.Equal("true", graph.VertexAttributes["Core"]["missing"]);
        Assert.Equal("src/Core/Core.csproj", graph.VertexAttributes["Core"]["path"]);
        Assert.Contains(
            payload.GetProperty("warnings").EnumerateArray(),
            warning => warning.GetProperty("message").GetString()!.Contains("src/Core/Core.csproj", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Conditions_and_imports_are_reported_not_evaluated()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("Lib/Lib.csproj", Library);
        temp.WriteFile("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <Import Project="..\build\common.props" />
              <PropertyGroup Condition="'$(Configuration)' == 'Release'"><OutputType>Exe</OutputType></PropertyGroup>
              <ItemGroup Condition="'$(UseLib)' == 'true'">
                <ProjectReference Include="..\Lib\Lib.csproj" />
              </ItemGroup>
            </Project>
            """);

        var (exitCode, payload, graph, _) = await ImportAsync($"import dotnet {temp.GetPath("App/App.csproj")}");

        Assert.Equal(0, exitCode);
        Assert.Equal(["App->Lib"], Edges(graph));
        Assert.False(graph.VertexAttributes["App"].ContainsKey("outputType"));
        var messages = payload.GetProperty("warnings").EnumerateArray().Select(warning => warning.GetProperty("message").GetString()!).ToArray();
        Assert.Equal(3, messages.Length);
        Assert.Contains(messages, message => message.Contains("Import", StringComparison.Ordinal) && message.Contains("common.props", StringComparison.Ordinal));
        Assert.Contains(messages, message => message.Contains("OutputType", StringComparison.Ordinal) && message.Contains("condition", StringComparison.Ordinal));
        Assert.Contains(messages, message => message.Contains("ProjectReference", StringComparison.Ordinal) && message.Contains("condition", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Defaults_come_from_the_sdk_and_are_left_out_where_it_is_not_known()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("Web/Web.csproj", """<Project Sdk="Microsoft.NET.Sdk.BlazorWebAssembly"></Project>""");
        temp.WriteFile("Other/Other.csproj", """<Project Sdk="Contoso.Sdk/1.0"></Project>""");
        temp.WriteFile("Razor/Razor.csproj", """<Project Sdk="Microsoft.NET.Sdk.Razor"></Project>""");
        var slnx = temp.WriteFile("All.slnx", """
            <Solution>
              <Project Path="Web/Web.csproj" />
              <Project Path="Other/Other.csproj" />
              <Project Path="Razor/Razor.csproj" />
            </Solution>
            """);

        var (exitCode, _, graph, _) = await ImportAsync($"import dotnet {slnx}");

        Assert.Equal(0, exitCode);
        Assert.Equal("Exe", graph.VertexAttributes["Web"]["outputType"]);
        Assert.False(graph.VertexAttributes["Web"].ContainsKey("isPackable"));
        Assert.False(graph.VertexAttributes["Other"].ContainsKey("outputType"));
        Assert.False(graph.VertexAttributes["Other"].ContainsKey("isPackable"));
        Assert.Equal("Library", graph.VertexAttributes["Razor"]["outputType"]);
        Assert.Equal("true", graph.VertexAttributes["Razor"]["isPackable"]);
    }

    [Fact]
    public async Task This_repository_imports_with_its_known_projects()
    {
        var solution = Path.Combine(Path.GetDirectoryName(Site.LlmsTxtTests.FindDocs())!, "Net.Code.Graph.slnx");

        var (exitCode, _, graph, _) = await ImportAsync($"import dotnet {solution}");

        Assert.Equal(0, exitCode);
        Assert.Contains(graph.Edges, edge => edge.Source == "Net.Code.Graph.Tool" && edge.Target == "Net.Code.Graph");
        Assert.Contains(graph.Edges, edge => edge.Source == "Net.Code.Graph.UnitTests" && edge.Target == "Net.Code.Graph.Tool");
        Assert.Equal("true", graph.VertexAttributes["Net.Code.Graph.UnitTests"]["isTest"]);
        Assert.Equal("false", graph.VertexAttributes["Net.Code.Graph"]["isTest"]);
        Assert.Equal("Exe", graph.VertexAttributes["Net.Code.Graph.Tool"]["outputType"]);
        Assert.Equal("src/Net.Code.Graph/Net.Code.Graph.csproj", graph.VertexAttributes["Net.Code.Graph"]["path"]);
        Assert.All(graph.Vertices, vertex => Assert.False(graph.VertexAttributes[vertex].ContainsKey("missing"), vertex));
    }

    [Fact]
    public async Task The_imported_graph_ordered_lists_each_project_before_the_projects_it_references()
    {
        using var temp = Shop();
        var import = new RecordingConsole();
        await GraphCli.RunAsync(["import", "dotnet", temp.GetPath("Shop.slnx")], import, new FakeProcessRunner());
        var order = new RecordingConsole { Input = new StringReader(import.OutputText) };

        var exitCode = await GraphCli.RunAsync(["run", "topological-sort", "--input", "-", "--json"], order, new FakeProcessRunner());

        using var document = JsonDocument.Parse(order.OutputText);
        Assert.Equal(0, exitCode);
        Assert.Equal(
            ["App.Tests", "App", "Lib", "Core"],
            document.RootElement.GetProperty("order").EnumerateArray().Select(vertex => vertex.GetString()));
    }

    [Fact]
    public async Task Text_output_is_dot_on_standard_output_and_warnings_go_to_standard_error()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("App/App.csproj", """<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><ProjectReference Include="..\Gone\Gone.csproj" /></ItemGroup></Project>""");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["import", "dotnet", temp.GetPath("App/App.csproj")], console, new FakeProcessRunner());

        Assert.Equal(0, exitCode);
        Assert.StartsWith("digraph", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("\"App\" -> \"Gone\"", console.OutputText, StringComparison.Ordinal);
        Assert.Contains("App.csproj", Assert.Single(console.ErrorLines), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("dot", "digraph")]
    [InlineData("graphml", "<graphml")]
    [InlineData("gml", "graph [")]
    [InlineData("json", "{")]
    [InlineData("edge-list", "source,target,kind")]
    public async Task To_names_the_output_format(string format, string start)
    {
        using var temp = Shop();
        var output = temp.GetPath("out.txt");

        var (exitCode, payload, _, _) = await ImportAsync($"import dotnet {temp.GetPath("Shop.slnx")} --to {format} --output {output}", read: false);

        Assert.Equal(0, exitCode);
        Assert.Equal(format, payload.GetProperty("format").GetString());
        Assert.Equal(output, payload.GetProperty("outputPath").GetString());
        Assert.StartsWith(start, File.ReadAllText(output), StringComparison.Ordinal);
        Assert.Equal(File.ReadAllText(output), payload.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Edge_list_output_writes_the_vertex_table_on_request()
    {
        using var temp = Shop();
        var vertices = temp.GetPath("projects.csv");

        var (exitCode, _, _, console) = await ImportAsync(
            $"import dotnet {temp.GetPath("Shop.slnx")} --to edge-list --vertices-output {vertices}",
            read: false);

        Assert.Equal(0, exitCode);
        Assert.Empty(console.ErrorLines);
        Assert.StartsWith("id,kind,path,targetFrameworks,outputType,isPackable,isTest\nApp,project,src/App/App.csproj,net11.0,Exe,false,false\n", File.ReadAllText(vertices), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Shop.txt", "Shop.txt")]
    [InlineData("None.slnx", "None.slnx")]
    public async Task An_unknown_or_missing_input_is_a_usage_error(string file, string named)
    {
        using var temp = Shop();
        temp.WriteFile("Shop.txt", "text");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["import", "dotnet", temp.GetPath(file), "--json"], console, new FakeProcessRunner());

        Assert.Equal(1, exitCode);
        Assert.Contains(named, console.ErrorText, StringComparison.Ordinal);
        Assert.Contains("usage-error", console.OutputText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_malformed_project_is_a_parse_error_naming_the_file()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("App/App.csproj", "<Project><ItemGroup></Project>");
        var console = new RecordingConsole();

        var exitCode = await GraphCli.RunAsync(["import", "dotnet", temp.GetPath("App/App.csproj")], console, new FakeProcessRunner());

        Assert.Equal(3, exitCode);
        Assert.Contains("App.csproj", console.ErrorText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_payload_validates_against_its_schema()
    {
        using var temp = Shop();
        var console = new RecordingConsole();

        await GraphCli.RunAsync(["import", "dotnet", temp.GetPath("Shop.slnx"), "--packages", "--json"], console, new FakeProcessRunner());

        var schema = JsonNode.Parse(File.ReadAllText(Path.Combine(CliJsonSchemaTests.SchemaFolder, "import-dotnet.json")))!.AsObject();
        Assert.Empty(JsonSchemaValidator.Validate(schema, JsonNode.Parse(console.OutputText)));
    }

    private static string[] Edges(GraphDocument graph) => [.. graph.Edges.Select(edge => $"{edge.Source}->{edge.Target}")];

    private static async Task<(int ExitCode, JsonElement Payload, GraphDocument Graph, RecordingConsole Console)> ImportAsync(string commandLine, bool read = true)
    {
        var console = new RecordingConsole();
        string[] args = [.. commandLine.Split(' '), "--json", .. read ? new[] { "--to", "json" } : []];

        var exitCode = await GraphCli.RunAsync(args, console, new FakeProcessRunner());

        using var document = JsonDocument.Parse(console.OutputText);
        var payload = document.RootElement.Clone();
        Assert.Equal("import dotnet", payload.GetProperty("command").GetString());
        var graph = read ? GraphReader.Read(payload.GetProperty("text").GetString()!, GraphFormat.Json) : null!;
        return (exitCode, payload, graph, console);
    }
}
