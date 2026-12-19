using System.Numerics;
using Net.Code.Graph.Algorithms.Matching;
using Net.Code.Graph.Core;

namespace Net.Code.Graph;

/// <summary>
/// The assignment problem: pair the rows of a cost matrix with its columns, such as workers with jobs, so that the
/// total cost is as small as possible.
/// </summary>
public static class Assignment
{
    /// <summary>
    /// Finds a minimum-cost assignment with the Hungarian algorithm: every row gets a different column, or, when there
    /// are more rows than columns, every column gets a different row.
    /// </summary>
    /// <remarks>
    /// Costs may be negative. The algorithm keeps a potential per row and per column (the Jonker-Volgenant form of
    /// Kuhn and Munkres's method) and adds one row at a time along a cheapest augmenting path, in
    /// O(n² · m) for <c>n</c> rows and <c>m</c> columns with <c>n ≤ m</c>, which is O(n³) for a square matrix. The
    /// arithmetic is checked, so an overflow throws. Among assignments of equal cost, the one found first in row and
    /// column order is returned, the same on every run. The result keeps the final potentials
    /// (<see cref="AssignmentResult{TCost}.RowPotentials"/> and <see cref="AssignmentResult{TCost}.ColumnPotentials"/>),
    /// which prove the assignment optimal.
    /// </remarks>
    /// <typeparam name="TCost">The cost type, such as <see cref="int"/>, <see cref="long"/>, <see cref="double"/> or <see cref="decimal"/>.</typeparam>
    /// <param name="costs">The cost of assigning each row (first index) to each column (second index).</param>
    /// <param name="cancellationToken">A token that cancels the computation.</param>
    /// <returns>The assignment and its total cost.</returns>
    /// <exception cref="ArgumentException">A cost is not a finite number.</exception>
    /// <exception cref="OverflowException">A sum of costs does not fit in <typeparamref name="TCost"/>.</exception>
    /// <exception cref="OperationCanceledException">The computation was cancelled.</exception>
    public static AssignmentResult<TCost> Hungarian<TCost>(TCost[,] costs, CancellationToken cancellationToken = default)
        where TCost : INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(costs);
        foreach (var cost in costs)
        {
            if (!TCost.IsFinite(cost))
            {
                throw new ArgumentException($"Every cost must be a finite number; found {cost}.", nameof(costs));
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        var rows = costs.GetLength(0);
        var columns = costs.GetLength(1);
        var transposed = rows > columns;
        var assigned = transposed
            ? AssignmentCore.Hungarian(columns, rows, (r, c) => costs[c, r], cancellationToken, out var columnPotentials, out var rowPotentials)
            : AssignmentCore.Hungarian(rows, columns, (r, c) => costs[r, c], cancellationToken, out rowPotentials, out columnPotentials);

        var columnOfRow = new int[rows];
        var rowOfColumn = new int[columns];
        Array.Fill(columnOfRow, -1);
        Array.Fill(rowOfColumn, -1);
        var total = TCost.Zero;
        for (var i = 0; i < assigned.Length; i++)
        {
            var (row, column) = transposed ? (assigned[i], i) : (i, assigned[i]);
            columnOfRow[row] = column;
            rowOfColumn[column] = row;
            total = checked(total + costs[row, column]);
        }

        return new AssignmentResult<TCost>(columnOfRow, rowOfColumn, assigned.Length, total, rowPotentials, columnPotentials);
    }
}
