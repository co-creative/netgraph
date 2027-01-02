namespace Net.Code.Graph.Tool.Mcp;

/// <summary>
/// Resolves the paths a client names against the server's root, and refuses any path that ends up outside it, through
/// <c>..</c>, an absolute path or a symbolic link, before anything is read or written.
/// </summary>
internal sealed class McpFileAccess
{
    /// <summary>More links than any system follows in one path (Linux 40, Windows 63).</summary>
    private const int MaxLinks = 64;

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

        Root = Path.TrimEndingDirectorySeparator(ResolveLinks(full) ?? full);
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
        return ResolveLinks(Path.GetFullPath(path, Root)) is { } resolved && IsInside(resolved) ? resolved : null;
    }

    private bool IsInside(string full) =>
        string.Equals(Path.TrimEndingDirectorySeparator(full), Root, PathComparison) ||
        full.StartsWith(Root + Path.DirectorySeparatorChar, PathComparison);

    /// <summary>
    /// <paramref name="fullPath"/> with every link along it followed as the system does, also the links along the target of
    /// a link; <see langword="null"/> when the links don't end.
    /// </summary>
    private static string? ResolveLinks(string fullPath)
    {
        var current = Path.GetPathRoot(fullPath)!;
        var pending = new Stack<string>(Parts(fullPath).Reverse());
        var links = 0;
        while (pending.TryPop(out var part))
        {
            if (part is "." or "..")
            {
                current = part == "." ? current : Path.GetDirectoryName(current) ?? current;
                continue;
            }

            var next = Path.Combine(current, part);
            if (LinkTarget(next) is not { } target)
            {
                current = next;
                continue;
            }

            if (++links > MaxLinks)
            {
                return null;
            }

            // A relative target continues from the folder of the link.
            if (Path.GetPathRoot(target) is { Length: > 0 } targetRoot)
            {
                current = Path.GetFullPath(targetRoot, current);
            }

            foreach (var targetPart in Parts(target).Reverse())
            {
                pending.Push(targetPart);
            }
        }

        return current;
    }

    private static string[] Parts(string path) => path[(Path.GetPathRoot(path)?.Length ?? 0)..].Split(
        [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);

    private static string? LinkTarget(string path)
    {
        try
        {
            FileSystemInfo info = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
            return info.LinkTarget;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null; // Can't be followed: compare the path as written.
        }
    }
}
