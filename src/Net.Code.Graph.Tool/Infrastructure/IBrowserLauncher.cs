using System.Diagnostics;

namespace Net.Code.Graph.Tool.Infrastructure;

/// <summary>Opens a local file in the user's default browser.</summary>
internal interface IBrowserLauncher
{
    /// <summary>Opens <paramref name="path"/>; returns <see langword="false"/> when no browser could be started.</summary>
    bool TryOpen(string path);
}

internal sealed class SystemBrowserLauncher : IBrowserLauncher
{
    private SystemBrowserLauncher()
    {
    }

    public static SystemBrowserLauncher Instance { get; } = new();

    public bool TryOpen(string path)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return true;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }
}
