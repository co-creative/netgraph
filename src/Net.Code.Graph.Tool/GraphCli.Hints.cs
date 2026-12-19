namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>
    /// The next step the tool suggests with an error, where it knows one. Every <c>'graph …'</c> a hint quotes is a
    /// real command line of the tool; a test checks it.
    /// </summary>
    private static class CliHints
    {
        /// <summary>For an option that names a vertex the graph does not have.</summary>
        public static string UnknownVertex(string input) =>
            $"Vertex ids are case-sensitive and must match the input exactly; 'graph run components --input {input} --json' lists every vertex id.";

        /// <summary>For a shortest-path algorithm that rejects a negative edge weight.</summary>
        public static string NegativeWeight { get; } =
            "Run 'graph run shortest-path --algorithm bellman-ford' instead, which allows negative weights.";

        /// <summary>For an algorithm that needs a graph without cycles.</summary>
        public static string FindCycle(string input) =>
            $"Run 'graph run topological-sort --input {input}' to see the vertices on a cycle.";

        /// <summary>For an all-pairs table that would be larger than <c>--max-vertices</c> allows.</summary>
        public static string AllPairsSize(string input) =>
            $"Raise '--max-vertices', or run 'graph run shortest-path --input {input} --source <s> --target <t>' for one pair of vertices.";

        /// <summary>For Johnson's algorithm on a graph with a negative cycle.</summary>
        public static string NegativeCycle(string input) =>
            $"Run 'graph run all-pairs --input {input} --algorithm floyd-warshall' to see the negative cycle.";

        /// <summary>For a matching that needs two sides on a graph with a cycle of odd length.</summary>
        public static string OddCycle(string input, string oddCycle) =>
            $"The cycle {oddCycle} has an odd number of edges, so no split into two sides exists; 'graph run bipartite --input {input}' shows the same cycle.";

        /// <summary>For a render that needs Graphviz when it is not installed.</summary>
        public static string InstallGraphviz { get; } =
            "Install Graphviz, or run 'graph render --layout msagl --format svg', which needs no Graphviz.";

        /// <summary>For text on standard input whose format can't be detected.</summary>
        public static string InputFormat { get; } = "Add '--input-format graphml', 'dot', 'gml', 'json' or 'edge-list' to name the format of the input.";

        /// <summary>For a schema asked for a command that has none.</summary>
        public static string SchemaList { get; } = "Run 'graph schema --list' to see the commands that have a schema.";

        /// <summary>For a question key that is not in the catalogue.</summary>
        public static string QuestionList { get; } = "Run 'graph questions' to list the question keys.";

        /// <summary>For a question input that is wrong, left out, or a question that does not fit the graph.</summary>
        public static string QuestionInputs(string question) =>
            $"Run 'graph questions {question}' to see its inputs and the graphs it applies to.";

        /// <summary>For <c>--verify</c> on a command that has no checker.</summary>
        public static string Verify { get; } =
            $"Only these commands check their result with '--verify': {string.Join(", ", VerifiableCommands)}.";

        /// <summary>For a command line that does not parse.</summary>
        public static string CommandHelp(string command) =>
            command.Length == 0 ? "Run 'graph --help' to list the commands." : $"Run 'graph {command} --help' to list its options.";
    }
}
