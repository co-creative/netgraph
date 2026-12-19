namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>The kinds of failure of a command; each value is the process exit code of that failure.</summary>
    internal enum CliErrorCode
    {
        /// <summary>The command line or an option value is wrong.</summary>
        UsageError = 1,

        /// <summary>A file could not be read or written.</summary>
        IoError = 2,

        /// <summary>The input is not a valid graph in its format.</summary>
        GraphParseError = 3,

        /// <summary>The graph does not suit the algorithm, or lacks data it needs.</summary>
        AlgorithmError = 4,

        /// <summary>An external program the command needs, such as Graphviz, is not installed.</summary>
        DependencyMissing = 5,

        /// <summary>An external program failed.</summary>
        RuntimeError = 6,
    }

    /// <summary>A failure that the tool reports with an error code, a message and, where it knows one, the next step.</summary>
    private sealed class CliException(CliErrorCode code, string message, string? hint = null) : Exception(message)
    {
        public CliErrorCode Code { get; } = code;

        /// <summary>A sentence naming the next step, or <see langword="null"/>.</summary>
        public string? Hint { get; } = hint;

        public static CliException Usage(string message, string? hint = null) => new(CliErrorCode.UsageError, message, hint);

        /// <summary>The input lacks something the command needs, such as a vertex or a weight on an edge.</summary>
        public static CliException Algorithm(string message, string? hint = null) => new(CliErrorCode.AlgorithmError, message, hint);
    }
}
