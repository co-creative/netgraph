namespace Net.Code.Graph.Algorithms.Matching;

/// <summary>
/// A cell of an assignment's cost matrix: a row and a column. The verification of an
/// <see cref="AssignmentResult{TCost}"/> names the cells whose constraints fail.
/// </summary>
/// <param name="Row">The row index (first index of the cost matrix).</param>
/// <param name="Column">The column index (second index of the cost matrix).</param>
public readonly record struct AssignmentCell(int Row, int Column);
