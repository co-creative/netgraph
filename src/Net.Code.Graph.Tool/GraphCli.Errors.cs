using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using Net.Code.Graph.Tool.Json;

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

        /// <summary>Where in the input a parse error is, when the reader knows it.</summary>
        public ErrorLocation? Location { get; init; }

        public static CliException Usage(string message, string? hint = null) => new(CliErrorCode.UsageError, message, hint);

        /// <summary>The input lacks something the command needs, such as a vertex or a weight on an edge.</summary>
        public static CliException Algorithm(string message, string? hint = null) => new(CliErrorCode.AlgorithmError, message, hint);
    }

    /// <summary>The error payload a command writes with <c>--json</c>, for a failure found before the command runs.</summary>
    internal static string ErrorJson(string command, CliErrorCode code, string message, string? hint) =>
        SerializeJson(new ErrorPayload { Command = command, Error = new ErrorDetail(ErrorCodeName(code), (int)code, message, hint) });

    /// <summary>The name of an error code in the JSON error payload, such as <c>usage-error</c>.</summary>
    internal static string ErrorCodeName(CliErrorCode code) => code switch
    {
        CliErrorCode.UsageError => "usage-error",
        CliErrorCode.IoError => "io-error",
        CliErrorCode.GraphParseError => "graph-parse-error",
        CliErrorCode.AlgorithmError => "algorithm-error",
        CliErrorCode.DependencyMissing => "dependency-missing",
        CliErrorCode.RuntimeError => "runtime-error",
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Unknown error code."),
    };

    /// <summary>
    /// Where a reader's error is in <paramref name="text"/>: the line and column of a GraphML XML error, the line an
    /// edge-list error names, or the line and column of the character position a DOT error names; otherwise
    /// <see langword="null"/>.
    /// </summary>
    private static ErrorLocation? FindErrorLocation(FormatException exception, string text)
    {
        if (exception.InnerException is XmlException { LineNumber: > 0 } xml)
        {
            return new ErrorLocation(xml.LineNumber, xml.LinePosition > 0 ? xml.LinePosition : null);
        }

        if (LineInMessage().Match(exception.Message) is { Success: true } line)
        {
            return new ErrorLocation(int.Parse(line.Groups[1].Value, CultureInfo.InvariantCulture), null);
        }

        if (PositionInMessage().Match(exception.Message) is { Success: true } position &&
            int.TryParse(position.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var offset) &&
            offset <= text.Length)
        {
            var before = text.AsSpan(0, offset);
            var lineStart = before.LastIndexOf('\n') + 1;
            return new ErrorLocation(before.Count('\n') + 1, offset - lineStart + 1);
        }

        return null;
    }

    [GeneratedRegex(@"\bline (\d+)\b")]
    private static partial Regex LineInMessage();

    [GeneratedRegex(@"\bposition (\d+)\b")]
    private static partial Regex PositionInMessage();
}
