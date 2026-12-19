using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Net.Code.Graph.Serialization;

namespace Net.Code.Graph.Tool.Import;

/// <summary>The graph a .NET solution or project imports to.</summary>
/// <param name="Graph">The project (and package) reference graph.</param>
/// <param name="ProjectCount">The number of project vertices, missing projects included.</param>
/// <param name="PackageCount">The number of package vertices.</param>
/// <param name="Warnings">What was not evaluated, in the order it was found.</param>
internal sealed record DotnetImport(GraphDocument Graph, int ProjectCount, int PackageCount, IReadOnlyList<ImportWarning> Warnings);

/// <summary>A problem the import reports instead of guessing.</summary>
/// <param name="File">The file it is in, relative to the directory of the input, with forward slashes.</param>
/// <param name="Message">What was not read or evaluated, naming the element or property.</param>
internal sealed record ImportWarning(string File, string Message);

/// <summary>
/// Reads <c>.sln</c>, <c>.slnx</c> and project files as XML, without MSBuild, into a directed graph with an edge from
/// each project to every project (and, on request, package) it references.
/// </summary>
/// <remarks>
/// Properties come from the nearest <c>Directory.Build.props</c> and then the project, and central package versions
/// from the nearest <c>Directory.Packages.props</c>. Conditions are not evaluated, other imports are not read, and
/// <c>$(Property)</c> values that can't be resolved are not guessed: each is reported as an <see cref="ImportWarning"/>.
/// Projects keep the order of the solution, then the order in which references reach them. The work is linear in the
/// number of projects and references, with one read per file.
/// </remarks>
internal sealed partial class DotnetGraphReader
{
    private const string SolutionFolderType = "2150E333-8FDC-42A3-9474-1A3956D46DE8";

    private static readonly string[] ProjectExtensions = [".csproj", ".fsproj", ".vbproj"];

    /// <summary>
    /// The <c>OutputType</c> and <c>IsPackable</c> an SDK gives a project that doesn't set them, where they are known;
    /// a project of another SDK, or with a value not listed here, has no such attribute.
    /// </summary>
    private static readonly Dictionary<string, (string? OutputType, string? IsPackable)> SdkDefaults = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Microsoft.NET.Sdk"] = ("Library", "true"),
        ["Microsoft.NET.Sdk.Razor"] = ("Library", "true"),
        ["Microsoft.NET.Sdk.Web"] = ("Exe", null),
        ["Microsoft.NET.Sdk.BlazorWebAssembly"] = ("Exe", null),
        ["Microsoft.NET.Sdk.Worker"] = ("Exe", null),
    };

    private readonly string _baseDirectory;
    private readonly List<ImportWarning> _warnings = [];
    private readonly Dictionary<string, MsBuildFile?> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ProjectNode> _projects = [];
    private readonly Dictionary<string, ProjectNode> _projectsByPath = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<ProjectNode> _unread = new();

    private DotnetGraphReader(string baseDirectory) => _baseDirectory = baseDirectory;

    /// <summary>Whether the import reads a file, by its extension: a solution or a project.</summary>
    public static bool IsSupported(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".sln" or ".slnx" || IsProject(path);

    /// <summary>Imports a solution, or a project and every project it reaches.</summary>
    /// <param name="path">The full path of an existing <c>.sln</c>, <c>.slnx</c> or project file.</param>
    /// <param name="packages">Whether package references become package vertices and edges.</param>
    /// <exception cref="FormatException">A solution or project file is not well-formed XML.</exception>
    public static DotnetImport Read(string path, bool packages)
    {
        var reader = new DotnetGraphReader(Path.GetDirectoryName(path)!);
        foreach (var root in IsProject(path) ? [path] : reader.SolutionProjects(path))
        {
            reader.Reach(root, Relative(reader._baseDirectory, root), path, unresolved: false);
        }

        while (reader._unread.TryDequeue(out var node))
        {
            reader.ReadProject(node, packages);
        }

        return reader.ToImport();
    }

    private static bool IsProject(string path) =>
        ProjectExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private List<string> SolutionProjects(string path)
    {
        var text = File.ReadAllText(path);
        var listed = Path.GetExtension(path).Equals(".slnx", StringComparison.OrdinalIgnoreCase)
            ? Parse(text, path).Descendants().Where(element => element.Name.LocalName == "Project").Select(element => (string?)element.Attribute("Path") ?? string.Empty)
            : SlnProject().Matches(text)
                .Where(match => !match.Groups["type"].Value.Equals(SolutionFolderType, StringComparison.OrdinalIgnoreCase))
                .Select(match => match.Groups["path"].Value);

        var projects = new List<string>();
        foreach (var project in listed)
        {
            if (IsProject(project))
            {
                projects.Add(FullPath(Path.GetDirectoryName(path)!, project));
            }
            else
            {
                Warn(path, $"<Project Path=\"{project}\"> is not a .csproj, .fsproj or .vbproj project and is left out.");
            }
        }

        return projects;
    }

    /// <summary>
    /// The project at a path, added (and queued to be read, unless its path is unresolved) when it is new; the file
    /// that first lists it is where a missing project is reported.
    /// </summary>
    private ProjectNode Reach(string fullPath, string displayPath, string listedIn, bool unresolved)
    {
        if (!_projectsByPath.TryGetValue(fullPath, out var node))
        {
            node = new ProjectNode(fullPath, displayPath, listedIn) { Missing = unresolved };
            _projectsByPath.Add(fullPath, node);
            _projects.Add(node);
            if (!unresolved)
            {
                _unread.Enqueue(node);
            }
        }

        return node;
    }

    private void ReadProject(ProjectNode node, bool packages)
    {
        if (Load(node.FullPath) is not { } project)
        {
            node.Missing = true;
            Warn(node.ListedIn, $"The project '{node.DisplayPath}' was not found; it is kept as a missing project.");
            return;
        }

        var properties = new PropertyScope(node.FullPath);
        if (FindAbove(node.FullPath, "Directory.Build.props") is { } buildProps && Load(buildProps) is { } props)
        {
            ReadPropertiesAndImports(props, properties);
        }

        ReadPropertiesAndImports(project, properties);

        var packageReferences = project.Items("PackageReference").ToArray();
        node.TargetFrameworks = Property(project, properties, "TargetFrameworks", report: false) ?? Property(project, properties, "TargetFramework");
        var sdk = ((string?)project.Root.Attribute("Sdk"))?.Split('/')[0].Trim();
        var (defaultOutputType, defaultIsPackable) = SdkDefaults.GetValueOrDefault(sdk ?? string.Empty);
        node.OutputType = Property(project, properties, "OutputType", fallback: defaultOutputType);
        node.IsTest = string.Equals(Property(project, properties, "IsTestProject", report: false), "true", StringComparison.OrdinalIgnoreCase)
            || packageReferences.Any(item => item.Includes.Contains("Microsoft.NET.Test.Sdk", StringComparer.OrdinalIgnoreCase));
        node.IsPackable = Property(project, properties, "IsPackable", fallback: node.IsTest ? "false" : defaultIsPackable);

        var directory = Path.GetDirectoryName(project.Path)!;
        foreach (var item in project.Items("ProjectReference"))
        {
            WarnCondition(project, item);
            foreach (var include in item.Includes)
            {
                var (path, unresolved) = properties.Expand(include, project.Path);
                if (unresolved is null)
                {
                    var fullPath = FullPath(directory, path);
                    node.ProjectReferences.Add(Reach(fullPath, Relative(_baseDirectory, fullPath), project.Path, unresolved: false));
                }
                else
                {
                    Warn(project.Path, $"<ProjectReference Include=\"{include}\">: {properties.Describe(unresolved)}; the reference is kept as a missing project.");
                    node.ProjectReferences.Add(Reach(FullPath(directory, include), include.Replace('\\', '/'), project.Path, unresolved: true));
                }
            }
        }

        if (packages)
        {
            foreach (var item in packageReferences)
            {
                WarnCondition(project, item);
                foreach (var id in item.Includes)
                {
                    node.PackageReferences.Add((id, PackageVersion(project, properties, item, id)));
                }
            }
        }
    }

    /// <summary>The version of a package reference: its own, else the central one, else <c>unknown</c>.</summary>
    private string PackageVersion(MsBuildFile project, PropertyScope properties, MsBuildItem item, string id)
    {
        if ((item.Metadata("Version") ?? item.Metadata("VersionOverride")) is { } own)
        {
            return Resolve(own, project, properties, $"<PackageReference Include=\"{id}\">");
        }

        if (FindAbove(project.Path, "Directory.Packages.props") is { } path && Load(path) is { } central &&
            central.Items("PackageVersion").FirstOrDefault(entry => entry.Includes.Contains(id, StringComparer.OrdinalIgnoreCase))?.Metadata("Version") is { } version)
        {
            var scope = new PropertyScope(project.Path);
            scope.Read(central);
            return Resolve(version, central, scope, $"<PackageVersion Include=\"{id}\">");
        }

        return "unknown";
    }

    private string Resolve(string value, MsBuildFile file, PropertyScope properties, string element)
    {
        var (expanded, unresolved) = properties.Expand(value, file.Path);
        if (unresolved is null)
        {
            return expanded;
        }

        Warn(file.Path, $"{element}: {properties.Describe(unresolved)}; the version is 'unknown'.");
        return "unknown";
    }

    /// <summary>
    /// A property the graph reports: its unconditional value, expanded, or else <paramref name="fallback"/>. A property
    /// set only under a condition, or that can't be expanded, is left out, and reported when <paramref name="report"/>.
    /// </summary>
    private string? Property(MsBuildFile project, PropertyScope properties, string name, bool report = true, string? fallback = null)
    {
        if (properties.Values.TryGetValue(name, out var value))
        {
            var (expanded, unresolved) = properties.Expand(value, project.Path);
            if (unresolved is null)
            {
                return expanded;
            }

            if (report)
            {
                Warn(project.Path, $"<{name}>: {properties.Describe(unresolved)}; it is left out.");
            }

            return null;
        }

        if (properties.Conditional.TryGetValue(name, out var file))
        {
            if (report)
            {
                Warn(file, $"<{name}> is set only under a condition, which is not evaluated; it is left out.");
            }

            return null;
        }

        return fallback;
    }

    private void ReadPropertiesAndImports(MsBuildFile file, PropertyScope properties)
    {
        properties.Read(file);
        foreach (var import in file.Root.Elements().Where(element => element.Name.LocalName == "Import"))
        {
            var project = (string?)import.Attribute("Project") ?? string.Empty;
            if (!project.EndsWith("Directory.Packages.props", StringComparison.OrdinalIgnoreCase))
            {
                Warn(file.Path, $"<Import Project=\"{project}\"> is not read.");
            }
        }
    }

    private void WarnCondition(MsBuildFile file, MsBuildItem item)
    {
        if (item.Condition is { } condition)
        {
            Warn(file.Path, $"<{item.Kind} Include=\"{string.Join(';', item.Includes)}\"> is included without evaluating its condition \"{condition}\".");
        }
    }

    private MsBuildFile? Load(string path)
    {
        if (!_files.TryGetValue(path, out var file))
        {
            file = File.Exists(path) ? new MsBuildFile(path, Parse(File.ReadAllText(path), path)) : null;
            _files.Add(path, file);
        }

        return file;
    }

    private XElement Parse(string text, string path)
    {
        try
        {
            return XDocument.Parse(text).Root!;
        }
        catch (XmlException exception)
        {
            throw new FormatException($"{Relative(_baseDirectory, path)}: {exception.Message}", exception);
        }
    }

    /// <summary>The nearest file of a name in the directory of <paramref name="file"/> or a directory above it.</summary>
    private static string? FindAbove(string file, string fileName)
    {
        for (var directory = new FileInfo(file).Directory; directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private DotnetImport ToImport()
    {
        // A project is named by its file name, or by its path where two projects share a file name.
        var shortNames = _projects.ToDictionary(node => node, node => Path.GetFileNameWithoutExtension(node.DisplayPath));
        var counts = shortNames.Values.CountBy(name => name, StringComparer.OrdinalIgnoreCase).ToDictionary(StringComparer.OrdinalIgnoreCase);
        var names = _projects.ToDictionary(node => node, node => counts[shortNames[node]] > 1 ? node.DisplayPath : shortNames[node]);

        // The graph is written as JSON Graph Format and read back, which builds the GraphDocument through public API.
        var nodes = new JsonObject();
        var edges = new JsonArray();
        foreach (var node in _projects)
        {
            nodes[names[node]] = new JsonObject { ["metadata"] = node.Metadata() };
        }

        var packageCount = 0;
        foreach (var node in _projects)
        {
            foreach (var reference in node.ProjectReferences)
            {
                edges.Add(Edge(names[node], names[reference], new JsonObject { ["kind"] = "project" }));
            }

            foreach (var (id, version) in node.PackageReferences)
            {
                if (!nodes.ContainsKey(id))
                {
                    nodes[id] = new JsonObject { ["metadata"] = new JsonObject { ["kind"] = "package", ["version"] = version } };
                    packageCount++;
                }

                edges.Add(Edge(names[node], id, new JsonObject { ["kind"] = "package", ["version"] = version }));
            }
        }

        var document = new JsonObject { ["graph"] = new JsonObject { ["directed"] = true, ["nodes"] = nodes, ["edges"] = edges } };
        return new DotnetImport(GraphReader.Read(document.ToJsonString(), GraphFormat.Json), _projects.Count, packageCount, _warnings);

        static JsonObject Edge(string source, string target, JsonObject metadata) =>
            new() { ["source"] = source, ["target"] = target, ["metadata"] = metadata };
    }

    private void Warn(string file, string message) => _warnings.Add(new ImportWarning(Relative(_baseDirectory, file), message));

    private static string Relative(string baseDirectory, string path) => Path.GetRelativePath(baseDirectory, path).Replace('\\', '/');

    /// <summary>The full path of a path written in a solution or project, whose separators may be <c>\</c> or <c>/</c>.</summary>
    private static string FullPath(string directory, string path) =>
        Path.GetFullPath(Path.Combine(directory, path.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar)));

    [GeneratedRegex(@"^Project\(""\{(?<type>[^}]+)\}""\)\s*=\s*""[^""]*""\s*,\s*""(?<path>[^""]*)""", RegexOptions.Multiline)]
    private static partial Regex SlnProject();

    [GeneratedRegex(@"\$\(([A-Za-z_][A-Za-z0-9_.-]*)\)")]
    private static partial Regex PropertyReference();

    /// <summary>A project vertex, with what its file says.</summary>
    private sealed class ProjectNode(string fullPath, string displayPath, string listedIn)
    {
        public string FullPath { get; } = fullPath;

        /// <summary>The solution or project file that first lists the project.</summary>
        public string ListedIn { get; } = listedIn;

        /// <summary>The path relative to the input, or as written where it could not be resolved.</summary>
        public string DisplayPath { get; } = displayPath;

        public bool Missing { get; set; }

        public string? TargetFrameworks { get; set; }

        public string? OutputType { get; set; }

        public string? IsPackable { get; set; }

        public bool IsTest { get; set; }

        public List<ProjectNode> ProjectReferences { get; } = [];

        public List<(string Id, string Version)> PackageReferences { get; } = [];

        public JsonObject Metadata()
        {
            var metadata = new JsonObject { ["kind"] = "project", ["path"] = DisplayPath };
            if (Missing)
            {
                metadata["missing"] = "true";
                return metadata;
            }

            Add("targetFrameworks", TargetFrameworks);
            Add("outputType", OutputType);
            Add("isPackable", IsPackable);
            Add("isTest", IsTest ? "true" : "false");
            return metadata;

            void Add(string name, string? value)
            {
                if (value is not null)
                {
                    metadata[name] = value;
                }
            }
        }
    }

    /// <summary>A project or props file, read as XML.</summary>
    private sealed record MsBuildFile(string Path, XElement Root)
    {
        /// <summary>The items of a kind with an <c>Include</c>, in document order.</summary>
        public IEnumerable<MsBuildItem> Items(string kind) =>
            from itemGroup in Root.Elements()
            where itemGroup.Name.LocalName == "ItemGroup"
            from item in itemGroup.Elements()
            where item.Name.LocalName == kind && item.Attribute("Include") is not null
            select new MsBuildItem(
                kind,
                [.. item.Attribute("Include")!.Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)],
                (string?)item.Attribute("Condition") ?? (string?)itemGroup.Attribute("Condition"),
                item);
    }

    /// <summary>An item such as a <c>ProjectReference</c>, with the condition on it or on its group.</summary>
    private sealed record MsBuildItem(string Kind, IReadOnlyList<string> Includes, string? Condition, XElement Element)
    {
        /// <summary>Metadata given as an attribute or as a child element.</summary>
        public string? Metadata(string name) =>
            (string?)Element.Attribute(name) ?? Element.Elements().FirstOrDefault(child => child.Name.LocalName == name)?.Value;
    }

    /// <summary>The properties of one project: unconditional values, expanded as they are read, and conditional names.</summary>
    private sealed class PropertyScope(string projectPath)
    {
        public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>The properties set only under a condition, with the file that sets them first.</summary>
        public Dictionary<string, string> Conditional { get; } = new(StringComparer.OrdinalIgnoreCase);

        public void Read(MsBuildFile file)
        {
            foreach (var group in file.Root.Elements().Where(element => element.Name.LocalName == "PropertyGroup"))
            {
                foreach (var property in group.Elements())
                {
                    if (group.Attribute("Condition") is not null || property.Attribute("Condition") is not null)
                    {
                        Conditional.TryAdd(property.Name.LocalName, file.Path);
                    }
                    else
                    {
                        Values[property.Name.LocalName] = Expand(property.Value.Trim(), file.Path).Value;
                    }
                }
            }
        }

        /// <summary>
        /// Expands the <c>$(Name)</c> references of a value read from <paramref name="file"/>; also returns the first
        /// reference that can't be resolved, such as <c>$(SharedRoot)</c> or a property function, or
        /// <see langword="null"/>.
        /// </summary>
        public (string Value, string? Unresolved) Expand(string value, string file)
        {
            string? unresolved = null;
            var expanded = PropertyReference().Replace(value, match =>
            {
                if (Lookup(match.Groups[1].Value, file) is { } resolved)
                {
                    return resolved;
                }

                unresolved ??= match.Value;
                return match.Value;
            });
            var start = expanded.IndexOf("$(", StringComparison.Ordinal);
            return (expanded, unresolved ?? (start < 0 ? null : expanded[start..]));
        }

        /// <summary>Why a reference can't be resolved, as a phrase.</summary>
        public string Describe(string reference) =>
            PropertyReference().Match(reference) is { Success: true } match && match.Length == reference.Length && Conditional.ContainsKey(match.Groups[1].Value)
                ? $"{reference} is set only under a condition, which is not evaluated"
                : $"{reference} is not defined in the project or Directory.Build.props";

        private string? Lookup(string name, string file) => name switch
        {
            "MSBuildThisFileDirectory" => System.IO.Path.GetDirectoryName(file) + System.IO.Path.DirectorySeparatorChar,
            "MSBuildProjectDirectory" => System.IO.Path.GetDirectoryName(projectPath),
            "MSBuildProjectName" => System.IO.Path.GetFileNameWithoutExtension(projectPath),
            _ => Values.GetValueOrDefault(name),
        };
    }
}
