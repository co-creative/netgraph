using System.Numerics;
using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.Algorithms.Matching;

/// <summary>
/// A minimum-cost assignment of the rows of a cost matrix to its columns.
/// </summary>
/// <typeparam name="TCost">The cost type.</typeparam>
public sealed class AssignmentResult<TCost>
    where TCost : INumber<TCost>
{
    internal AssignmentResult(int[] columnOfRow, int[] rowOfColumn, int count, TCost totalCost, TCost[] rowPotentials, TCost[] columnPotentials)
    {
        ColumnOfRow = ReadOnlyResults.List(columnOfRow);
        RowOfColumn = ReadOnlyResults.List(rowOfColumn);
        Count = count;
        TotalCost = totalCost;
        RowPotentials = ReadOnlyResults.List(rowPotentials);
        ColumnPotentials = ReadOnlyResults.List(columnPotentials);
    }

    /// <summary>
    /// Gets the column assigned to each row, or -1 for a row left unassigned because the matrix has more rows than
    /// columns.
    /// </summary>
    public IReadOnlyList<int> ColumnOfRow { get; }

    /// <summary>
    /// Gets the row assigned to each column, or -1 for a column left unassigned because the matrix has more columns
    /// than rows.
    /// </summary>
    public IReadOnlyList<int> RowOfColumn { get; }

    /// <summary>
    /// Gets the number of assigned pairs: the smaller of the number of rows and the number of columns.
    /// </summary>
    public int Count { get; }

    /// <summary>
    /// Gets the sum of the costs of the assigned pairs, the smallest such sum over all assignments of
    /// <see cref="Count"/> pairs.
    /// </summary>
    public TCost TotalCost { get; }

    /// <summary>
    /// Gets the dual potential u of each row: u[i] + v[j] &lt;= costs[i, j] for every cell, with equality on assigned
    /// cells.
    /// </summary>
    /// <remarks>
    /// The potentials are the linear-programming dual of the assignment and prove it optimal: every assignment costs at
    /// least the sum of all potentials, and this one costs exactly that. They are normalised so that the side that can
    /// have unassigned lines (columns when there are at least as many columns as rows, rows otherwise) has potentials
    /// at most zero, and exactly zero on its unassigned lines. <see cref="Verify(TCost[,], double)"/> checks them.
    /// </remarks>
    public IReadOnlyList<TCost> RowPotentials { get; }

    /// <summary>
    /// Gets the dual potential v of each column: u[i] + v[j] &lt;= costs[i, j] for every cell, with equality on assigned
    /// cells.
    /// </summary>
    /// <remarks>See <see cref="RowPotentials"/> for the normalisation.</remarks>
    public IReadOnlyList<TCost> ColumnPotentials { get; }

    /// <summary>
    /// Checks this assignment against <paramref name="costs"/> and proves it optimal, in O(n · m).
    /// </summary>
    /// <remarks>
    /// It checks that the assignment is one-to-one and assigns every line of the smaller side, that
    /// u[i] + v[j] &lt;= costs[i, j] for every cell with equality on assigned cells, that the potentials of the larger
    /// side are at most zero and exactly zero on unassigned lines, and that <see cref="TotalCost"/> is the sum of the
    /// assigned costs. The claim is <see cref="CertificateClaim.Optimal"/>. Violations name the cells involved as
    /// <see cref="CertificateViolation{TVertex, TEdge}.Edges"/>; their vertex lists are empty, and a violation about a
    /// whole row or column names it in the message.
    /// </remarks>
    /// <param name="costs">The cost matrix to check against, with the dimensions the assignment was computed for.</param>
    /// <param name="tolerance">The relative tolerance for floating-point costs; integer and decimal costs compare exactly.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="costs"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="costs"/> has other dimensions than the assignment.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tolerance"/> is negative or not finite.</exception>
    public VerificationResult<int, AssignmentCell> Verify(TCost[,] costs, double tolerance = CostTolerance.Default) =>
        AssignmentChecker.Check(this, costs, tolerance);
}
