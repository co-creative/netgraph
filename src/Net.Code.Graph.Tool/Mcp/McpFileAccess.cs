namespace Net.Code.Graph.Tool.Mcp;

/// <summary>
/// Resolves the paths a client names against the server's root, and refuses any path that ends up outside it, through
/// <c>..</c>, an absolute path or a symbolic link, before anything is read or written.
/// </summary>
internal sealed class McpFileAccess
{
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>Creates the access rules for a root directory.</summary>
    /// <exception cref="DirectoryNotFoundException">The root does not exist.</exception>
    public McpFileAccess(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        var full = Path.GetFullPath(root);
        if (!Directory.Exists(full))
        {
            throw new DirectoryNotFoundException($"The root directory was not found: {full}");
        }

        Root = Path.TrimEndingDirectorySeparator(new DirectoryInfo(full).ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? full);
    }

    /// <summary>The root directory, with links resolved.</summary>
    public string Root { get; }

    /// <summary>
    /// The full path of <paramref name="path"/>, relative to the root unless absolute, with every link along it
    /// resolved; <see langword="null"/> when it is outside the root.
    /// </summary>
    public string? TryResolve(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var full = Path.GetFullPath(path, Root);
        if (!IsInside(full))
        {
            return null;
        }

        var current = Root;
        foreach (var segment in Path.GetRelativePath(Root, full).Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
            {
                continue;
            }

            current = Path.Combine(current, segment);
            FileSystemInfo entry = Directory.Exists(current) ? new DirectoryInfo(current) : new FileInfo(current);
            if (entry.Exists && entry.LinkTarget is not null)
            {
                current = entry.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? current;
                if (!IsInside(current))
                {
                    return null;
                }
            }
        }

        return current;
    }

    private bool IsInside(string full) =>
        string.Equals(Path.TrimEndingDirectorySeparator(full), Root, PathComparison) ||
        full.StartsWith(Root + Path.DirectorySeparatorChar, PathComparison);
}
