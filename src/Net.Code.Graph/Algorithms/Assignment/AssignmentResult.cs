using System.Numerics;

namespace Net.Code.Graph.Algorithms.Matching;

/// <summary>
/// A minimum-cost assignment of the rows of a cost matrix to its columns.
/// </summary>
/// <typeparam name="TCost">The cost type.</typeparam>
public sealed class AssignmentResult<TCost>
    where TCost : INumber<TCost>
{
    internal AssignmentResult(int[] columnOfRow, int[] rowOfColumn, int count, TCost totalCost)
    {
        ColumnOfRow = ReadOnlyResults.List(columnOfRow);
        RowOfColumn = ReadOnlyResults.List(rowOfColumn);
        Count = count;
        TotalCost = totalCost;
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
}
