using System.Collections.Immutable;
using Net.Code.Graph.Tool.Json;

namespace Net.Code.Graph.Tool;

internal static partial class GraphCli
{
    internal sealed partial class CommandRuntime
    {
        public int RunAssignment(Invocation invocation, string matrixPath, bool maximize, CancellationToken cancellationToken) =>
            ExecuteCommon(invocation, () =>
            {
                var text = IsStandardInput(matrixPath) ? _console.Input.ReadToEnd() : ReadInputFile(matrixPath, "--matrix").Text;
                CostMatrix matrix;
                try
                {
                    matrix = CostMatrixReader.Read(text);
                }
                catch (CostMatrixFormatException exception)
                {
                    throw new CliException(CliErrorCode.GraphParseError, exception.Message)
                    {
                        Location = exception.Line is { } line ? new ErrorLocation(line, null) : null,
                    };
                }

                // Maximizing is minimizing the negated values; totals and potentials are reported in the file's values.
                var costs = maximize ? Negated(matrix.Costs) : matrix.Costs;
                var assignment = Net.Code.Graph.Assignment.Hungarian(costs, cancellationToken);
                var rowPotentials = Potentials(matrix.Rows, assignment.RowPotentials, maximize);
                var columnPotentials = Potentials(matrix.Columns, assignment.ColumnPotentials, maximize);
                var result = new AssignmentPayload
                {
                    Maximize = maximize,
                    Rows = matrix.Rows,
                    Columns = matrix.Columns,
                    Pairs =
                    [
                        .. assignment.ColumnOfRow
                            .Select((column, row) => (row, column))
                            .Where(pair => pair.column >= 0)
                            .Select(pair => new AssignmentPairPayload(matrix.Rows[pair.row], matrix.Columns[pair.column], matrix.Costs[pair.row, pair.column])),
                    ],
                    TotalCost = maximize ? Negate(assignment.TotalCost) : WithoutNegativeZero(assignment.TotalCost),
                    RowPotentials = rowPotentials,
                    ColumnPotentials = columnPotentials,
                    Certificate = invocation.Verify ? new AssignmentCertificate(rowPotentials, columnPotentials) : null,
                    Verification = invocation.Verify ? VerificationPayload.From(assignment.Verify(costs), matrix.Rows, matrix.Columns) : null,
                };

                if (invocation.Json)
                {
                    WriteJson(invocation, result);
                    return ExitCodes.Success;
                }

                _console.WriteLine($"objective: {(maximize ? "maximize" : "minimize")}");
                _console.WriteLine($"rows: {result.Rows.Count}");
                _console.WriteLine($"columns: {result.Columns.Count}");
                _console.WriteLine($"totalCost: {Format(result.TotalCost)}");
                foreach (var pair in result.Pairs)
                {
                    _console.WriteLine($"assign: {pair.Row} -> {pair.Column} ({Format(pair.Cost)})");
                }

                WriteVerification(result.Verification);
                return ExitCodes.Success;
            });

        private static double[,] Negated(double[,] costs)
        {
            var negated = new double[costs.GetLength(0), costs.GetLength(1)];
            for (var row = 0; row < costs.GetLength(0); row++)
            {
                for (var column = 0; column < costs.GetLength(1); column++)
                {
                    negated[row, column] = Negate(costs[row, column]);
                }
            }

            return negated;
        }

        private static double Negate(double value) => WithoutNegativeZero(-value);

        /// <summary>The value, with a negative zero made positive so that JSON never shows <c>-0</c>.</summary>
        private static double WithoutNegativeZero(double value) => value == 0d ? 0d : value;

        private static ImmutableSortedDictionary<string, double> Potentials(IReadOnlyList<string> names, IReadOnlyList<double> potentials, bool maximize) =>
            names
                .Select((name, index) => KeyValuePair.Create(name, maximize ? Negate(potentials[index]) : WithoutNegativeZero(potentials[index])))
                .ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
    }
}
