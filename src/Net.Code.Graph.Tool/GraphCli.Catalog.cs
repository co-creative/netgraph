using System.CommandLine;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Net.Code.Graph.Serialization;
using Net.Code.Graph.Tool.Catalog;
using Net.Code.Graph.Tool.Infrastructure;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    /// <summary>The address the documentation site is published at.</summary>
    private const string SiteUrl = "https://co-creative.github.io/netgraph/";

    /// <summary>
    /// The site address of a page linked relative to <c>docs/</c>, such as <c>SHORTEST_PATHS.md</c>: Markdown pages
    /// are published as HTML, and a folder's <c>README.md</c> as its <c>index.html</c>.
    /// </summary>
    private static string PageUrl(string docsLink)
    {
        var page = docsLink.EndsWith("README.md", StringComparison.Ordinal)
            ? docsLink[..^"README.md".Length] + "index.html"
            : docsLink.EndsWith(".md", StringComparison.Ordinal) ? docsLink[..^3] + ".html" : docsLink;
        return SiteUrl + page;
    }

    private const string SamplePrefix = "samples/";

    private static readonly JsonSerializerOptions NodeOptions = new() { WriteIndented = true };

    /// <summary>The name of the documentation sample whose text <paramref name="text"/> is, or <see langword="null"/>.</summary>
    private static string? SampleName(string text)
    {
        var normalized = text.ReplaceLineEndings("\n");
        var assembly = typeof(GraphCli).Assembly;
        foreach (var resource in assembly.GetManifestResourceNames().Where(name => name.StartsWith(SamplePrefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
            if (reader.ReadToEnd().ReplaceLineEndings("\n") == normalized)
            {
                return Path.GetFileNameWithoutExtension(resource[SamplePrefix.Length..]);
            }
        }

        return null;
    }

    /// <summary>A word of a command line, in double quotes when it is empty or holds a space or a quote.</summary>
    private static string QuoteWord(string word) =>
        word.Length > 0 && !word.Any(c => char.IsWhiteSpace(c) || c is '"' or '\'')
            ? word
            : "\"" + word.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    /// <summary>The facts as one line of text output, such as <c>directed=true, vertices=6</c>.</summary>
    private static string FactsText(MeasuredFacts facts)
    {
        var parts = new List<string>
        {
            $"directed={Lower(facts.Directed)}",
            $"vertices={facts.VertexCount.ToString(CultureInfo.InvariantCulture)}",
            $"edges={facts.EdgeCount.ToString(CultureInfo.InvariantCulture)}",
        };
        Add("weighted", facts.Weighted);
        Add("hasNegativeWeights", facts.HasNegativeWeights);
        Add("isAcyclic", facts.IsAcyclic);
        Add("isBipartite", facts.IsBipartite);
        Add("hasHeuristic", facts.HasHeuristic);
        if (facts.Density is { } density)
        {
            parts.Add($"density={density.ToString("0.###", CultureInfo.InvariantCulture)}");
        }

        return string.Join(", ", parts);

        void Add(string name, bool? value)
        {
            if (value is { } known)
            {
                parts.Add($"{name}={Lower(known)}");
            }
        }

        static string Lower(bool value) => value ? "true" : "false";
    }

    /// <summary>What <c>graph solve</c> was asked.</summary>
    /// <param name="Question">The question key.</param>
    /// <param name="Input">The graph file, or <c>-</c> for standard input.</param>
    /// <param name="Inputs">The question inputs given, by option name without dashes.</param>
    /// <param name="ExplainOnly">Whether to stop after the choice.</param>
    /// <param name="NoVerify">Whether to skip the check of the result.</param>
    /// <param name="View">Whether and how to show the result in the viewer.</param>
    internal sealed record SolveRequest(string Question, string Input, IReadOnlyDictionary<string, string> Inputs, bool ExplainOnly, bool NoVerify, ResultViewRequest View);

    /// <summary>The question with a key, or a usage error that points to <c>graph questions</c>.</summary>
    private static Question FindQuestion(string key) =>
        QuestionCatalog.Default.Find(key)
            ?? throw CliException.Usage($"There is no question '{key}'.", CliHints.QuestionList);

    internal sealed partial class CommandRuntime
    {
        public int Questions(Invocation invocation, string? key) =>
            ExecuteCommon(invocation, () =>
            {
                var catalog = QuestionCatalog.Default;
                IReadOnlyList<Question> questions = key is null ? catalog.Questions : [FindQuestion(key)];
                if (invocation.Json)
                {
                    WriteJson(invocation, new QuestionsPayload { Version = catalog.Version, Questions = questions });
                    return ExitCodes.Success;
                }

                if (key is null)
                {
                    var width = questions.Max(question => question.Key.Length) + 2;
                    foreach (var question in questions)
                    {
                        _console.WriteLine(question.Key.PadRight(width) + question.Title);
                    }

                    return ExitCodes.Success;
                }

                WriteQuestion(questions[0]);
                return ExitCodes.Success;
            });

        /// <summary>
        /// Answers a question: reads the graph once, measures the facts the question's rules use, chooses a candidate,
        /// and runs the equivalent <c>graph run</c> command line in this process, so that its output is exactly what
        /// that command line prints.
        /// </summary>
        public Task<int> SolveAsync(Invocation invocation, SolveRequest request, Command root, CancellationToken cancellationToken) =>
            ExecuteCommonAsync(invocation, async () =>
            {
                var question = FindQuestion(request.Question);
                CheckInputs(question, request.Inputs);
                CheckResultView(invocation.Command, request.View);
                if (request.View.View && request.ExplainOnly)
                {
                    throw CliException.Usage("--view shows the result, so it does not apply with --explain-only.");
                }

                var standardInput = IsStandardInput(request.Input) ? _console.Input.ReadToEnd() : null;
                var graph = new CommandRuntime(new CapturedConsole(standardInput), _processRunner, _browser).LoadGraph(invocation, request.Input);
                var facts = new GraphFacts(
                    graph,
                    request.Inputs.GetValueOrDefault("weight-key") ?? question.Inputs.FirstOrDefault(input => input.Name == "weight-key")?.Default ?? GraphDocument.WeightAttribute,
                    request.Inputs.GetValueOrDefault("heuristic-key"));
                if (AlgorithmAdvisor.WhyNotApplicable(question, facts) is { } notApplicable)
                {
                    throw CliException.Algorithm(notApplicable, CliHints.QuestionInputs(question.Key));
                }

                var advice = AlgorithmAdvisor.Advise(question, facts);
                if (request.View.View && !ResultOverlays.Commands.Contains(advice.Choice.Command))
                {
                    throw ResultOverlays.Unsupported(advice.Choice.Command);
                }

                var command = root.Subcommands.Single(subcommand => subcommand.Name == "run")
                    .Subcommands.Single(subcommand => $"run {subcommand.Name}" == advice.Choice.Command);
                var reasons = advice.Reasons.ToList();
                var arguments = RunArguments(invocation, request, question, advice.Choice, command, reasons);
                var runCommand = string.Join(' ', ["graph", .. arguments.Select(QuoteWord)]);
                var links = new SolveLinks([.. question.Docs.Select(PageUrl)], PlaygroundUrl(question, request, standardInput));

                if (!invocation.Json)
                {
                    _console.WriteLine($"question: {question.Key}");
                    _console.WriteLine($"facts: {FactsText(facts.Measured)}");
                    _console.WriteLine($"algorithm: {advice.Choice.Algorithm}");
                    reasons.ForEach(reason => _console.WriteLine($"reason: {reason}"));
                    advice.Rejected.ToList().ForEach(rejection => _console.WriteLine($"rejected: {rejection.Algorithm}: {rejection.Reason}"));
                    _console.WriteLine($"run: {runCommand}");
                }

                if (request.ExplainOnly)
                {
                    if (invocation.Json)
                    {
                        WriteJson(invocation, new SolvePayload
                        {
                            Question = question.Key,
                            Facts = facts.Measured,
                            Choice = new SolveChoice(advice.Choice.Algorithm, reasons, runCommand),
                            Rejected = advice.Rejected,
                            Result = null,
                            Verification = null,
                            Links = links,
                        });
                    }

                    return ExitCodes.Success;
                }

                var verify = !request.NoVerify && VerifiableCommands.Contains(advice.Choice.Command);
                // The run's lines pass straight through, so a live view's address shows while it serves; with --json
                // its payload is kept to become the result.
                var run = new RunConsole(standardInput, _console, captureOutput: invocation.Json);
                string[] runArguments =
                [
                    .. arguments,
                    .. invocation.Json ? ["--json"] : Array.Empty<string>(),
                    .. verify ? ["--verify"] : Array.Empty<string>(),
                    .. ViewArguments(request.View),
                ];
                var exitCode = await RunAsync(runArguments, run, _processRunner, cancellationToken, _browser).ConfigureAwait(false);
                if (!invocation.Json)
                {
                    return exitCode;
                }

                var payload = JsonNode.Parse(string.Join('\n', run.OutputLines))!.AsObject();
                if (exitCode != ExitCodes.Success)
                {
                    // The run's error payload, reported as the error of 'solve'.
                    payload["command"] = invocation.Command;
                    _console.WriteLine(payload.ToJsonString(NodeOptions));
                    return exitCode;
                }

                var verification = payload["verification"]?.Deserialize(GraphCliJsonContext.Default.VerificationPayload);
                foreach (var field in (string[])["schemaVersion", "command", "certificate", "verification"])
                {
                    payload.Remove(field);
                }

                WriteJson(invocation, new SolvePayload
                {
                    Question = question.Key,
                    Facts = facts.Measured,
                    Choice = new SolveChoice(advice.Choice.Algorithm, reasons, runCommand),
                    Rejected = advice.Rejected,
                    Result = payload,
                    Verification = verification,
                    Links = links,
                });
                return ExitCodes.Success;
            });

        /// <summary>The <c>--view</c> options of <c>solve</c>, passed on to the <c>run</c> command it runs.</summary>
        private static IEnumerable<string> ViewArguments(ResultViewRequest view)
        {
            if (!view.View)
            {
                yield break;
            }

            yield return "--view";
            if (view.Output is { } output)
            {
                yield return "--output";
                yield return output;
            }

            if (view.NoOpen)
            {
                yield return "--no-open";
            }

            if (view.Live)
            {
                yield return "--live";
            }
        }

        /// <summary>Fails with a usage error on an input the question does not take, or a required input left out.</summary>
        private static void CheckInputs(Question question, IReadOnlyDictionary<string, string> inputs)
        {
            if (inputs.Keys.FirstOrDefault(name => question.Inputs.All(input => input.Name != name)) is { } unknown)
            {
                throw CliException.Usage($"'--{unknown}' is not an input of the question '{question.Key}'.", CliHints.QuestionInputs(question.Key));
            }

            if (question.Inputs.FirstOrDefault(input => input.Required && !inputs.ContainsKey(input.Name)) is { } missing)
            {
                throw CliException.Usage($"The question '{question.Key}' needs '--{missing.Name}'.", CliHints.QuestionInputs(question.Key));
            }
        }

        /// <summary>
        /// The words of the equivalent <c>graph run</c> command line, without <c>graph</c>: the command, the input and how
        /// to read it, the question inputs the command takes, and the candidate's fixed options. An input the command
        /// does not take is left out, and a reason says so.
        /// </summary>
        private static List<string> RunArguments(Invocation invocation, SolveRequest request, Question question, Candidate candidate, Command command, List<string> reasons)
        {
            List<string> words = [.. candidate.Command.Split(' '), "--input", request.Input];
            if (invocation.Input.Format is { } format)
            {
                words.AddRange(["--input-format", format]);
            }

            if (invocation.Input.Undirected)
            {
                words.Add("--undirected");
            }

            if (invocation.Input.Vertices is { } vertices)
            {
                words.AddRange(["--vertices", vertices]);
            }

            foreach (var input in question.Inputs.Where(input => request.Inputs.ContainsKey(input.Name)))
            {
                if (command.Options.Any(option => option.Name == "--" + input.Name))
                {
                    words.AddRange(["--" + input.Name, request.Inputs[input.Name]]);
                }
                else
                {
                    reasons.Add($"'graph {candidate.Command}' has no '--{input.Name}', so the run leaves it out.");
                }
            }

            words.AddRange(candidate.Arguments);
            return words;
        }

        /// <summary>The playground with the question asked, when the input is a documentation sample and the playground has the question.</summary>
        private static string? PlaygroundUrl(Question question, SolveRequest request, string? standardInput)
        {
            if (question.PlaygroundAsk is null)
            {
                return null;
            }

            var text = standardInput ?? (File.Exists(request.Input) ? File.ReadAllText(request.Input) : null);
            if (text is null || SampleName(text) is not { } sample)
            {
                return null;
            }

            var query = new List<string> { "sample=" + Uri.EscapeDataString(sample), "ask=" + Uri.EscapeDataString(question.PlaygroundAsk) };
            if ((request.Inputs.GetValueOrDefault("source") ?? request.Inputs.GetValueOrDefault("start")) is { } from)
            {
                query.Add("from=" + Uri.EscapeDataString(from));
            }

            if (request.Inputs.GetValueOrDefault("target") is { } to)
            {
                query.Add("to=" + Uri.EscapeDataString(to));
            }

            return $"{SiteUrl}playground/?{string.Join('&', query)}";
        }

        private void WriteQuestion(Question question)
        {
            _console.WriteLine($"key: {question.Key}");
            _console.WriteLine($"title: {question.Title}");
            _console.WriteLine($"appliesTo: {question.AppliesTo}");
            _console.WriteLine($"problems: {string.Join("; ", question.Problems)}");
            _console.WriteLine($"inputs: {(question.Inputs.Count == 0 ? "none" : string.Join(", ", question.Inputs.Select(Describe)))}");
            _console.WriteLine("candidates:");
            foreach (var candidate in question.Candidates)
            {
                _console.WriteLine($"  {candidate.Algorithm}: {string.Join(' ', ["graph", candidate.Command, .. candidate.Arguments])}");
            }

            _console.WriteLine($"docs: {string.Join(", ", question.Docs.Select(PageUrl))}");
            if (question.PlaygroundAsk is not null)
            {
                _console.WriteLine($"playground: {question.PlaygroundAsk}");
            }

            static string Describe(QuestionInput input) =>
                $"--{input.Name} ({input.Kind}{(input.Required ? ", required" : input.Default is null ? string.Empty : $", default {input.Default}")})";
        }
    }

    /// <summary>
    /// The console of the command <c>graph solve</c> runs: standard input replayed from text, errors passed on, and
    /// output passed on or, with <paramref name="captureOutput"/>, collected.
    /// </summary>
    private sealed class RunConsole(string? input, IGraphToolConsole target, bool captureOutput) : IGraphToolConsole
    {
        public TextReader Input { get; } = input is null ? TextReader.Null : new StringReader(input);

        public List<string> OutputLines { get; } = [];

        public void WriteLine(string message)
        {
            if (captureOutput)
            {
                OutputLines.Add(message);
            }
            else
            {
                target.WriteLine(message);
            }
        }

        public void WriteErrorLine(string message) => target.WriteErrorLine(message);
    }

    /// <summary>A console for a command that <c>graph solve</c> runs: standard input replayed from text, output collected.</summary>
    private sealed class CapturedConsole(string? input) : IGraphToolConsole
    {
        public TextReader Input { get; } = input is null ? TextReader.Null : new StringReader(input);

        public List<string> OutputLines { get; } = [];

        public List<string> ErrorLines { get; } = [];

        public void WriteLine(string message) => OutputLines.Add(message);

        public void WriteErrorLine(string message) => ErrorLines.Add(message);
    }
}
