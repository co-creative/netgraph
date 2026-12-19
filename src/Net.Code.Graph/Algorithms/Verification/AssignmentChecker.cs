using System.Numerics;
using Net.Code.Graph.Algorithms.Matching;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>
/// Checks an assignment against its linear-programming dual in O(n · m). With n &lt;= m (every row assigned), the
/// potentials prove the assignment optimal when u[i] + v[j] &lt;= c[i, j] for every cell, equality holds on every
/// assigned cell, and every column potential is at most zero and exactly zero on unassigned columns: any other
/// assignment then costs at least the sum of all potentials, which is what this one costs. With more rows than
/// columns, rows and columns swap roles.
/// </summary>
internal static class AssignmentChecker
{
    public static VerificationResult<int, AssignmentCell> Check<TCost>(AssignmentResult<TCost> result, TCost[,] costs, double tolerance)
        where TCost : INumber<TCost>
    {
        ArgumentNullException.ThrowIfNull(costs);
        CostTolerance.Validate(tolerance, nameof(tolerance));
        var (rows, columns) = (costs.GetLength(0), costs.GetLength(1));
        if (rows != result.ColumnOfRow.Count || columns != result.RowOfColumn.Count
            || rows != result.RowPotentials.Count || columns != result.ColumnPotentials.Count)
        {
            throw new ArgumentException(
                $"The cost matrix is {rows} x {columns}, but the result is for a {result.ColumnOfRow.Count} x {result.RowOfColumn.Count} matrix.",
                nameof(costs));
        }

        var compare = new CostTolerance<TCost>(tolerance);
        var violations = new Violations<int, AssignmentCell>();
        var rowsAssigned = rows <= columns;
        CheckOneToOne(result.ColumnOfRow, result.RowOfColumn, "row", "column", mustAssign: rowsAssigned, row => new AssignmentCell(row, result.ColumnOfRow[row]), violations);
        CheckOneToOne(result.RowOfColumn, result.ColumnOfRow, "column", "row", mustAssign: !rowsAssigned, column => new AssignmentCell(result.RowOfColumn[column], column), violations);
        if (!violations.IsEmpty)
        {
            return violations.ToResult(CertificateClaim.Optimal);
        }

        var total = TCost.Zero;
        for (var i = 0; i < rows; i++)
        {
            for (var j = 0; j < columns; j++)
            {
                if (!CostTolerance.TryAdd<TCost>(result.RowPotentials[i], result.ColumnPotentials[j], out var dual))
                {
                    violations.Add(CertificateViolationKind.Overflow, $"u[{i}] + v[{j}] overflows the cost type.", [], [new(i, j)]);
                    continue;
                }

                var assigned = result.ColumnOfRow[i] == j;
                if (!compare.LessOrEqual(dual, costs[i, j]))
                {
                    violations.Add(
                        CertificateViolationKind.Potential,
                        $"Cell ({i}, {j}): u[{i}] + v[{j}] = {dual} exceeds the cost {costs[i, j]}, so a cheaper assignment may use it.",
                        [],
                        [new(i, j)]);
                }
                else if (assigned && !compare.AreEqual(dual, costs[i, j]))
                {
                    violations.Add(
                        CertificateViolationKind.Potential,
                        $"Assigned cell ({i}, {j}): u[{i}] + v[{j}] = {dual} is below the cost {costs[i, j]}.",
                        [],
                        [new(i, j)]);
                }

                if (assigned && !CostTolerance.TryAdd<TCost>(total, costs[i, j], out total))
                {
                    violations.Add(CertificateViolationKind.Overflow, "The total cost overflows the cost type.", [], []);
                    return violations.ToResult(CertificateClaim.Optimal);
                }
            }
        }

        if (rowsAssigned)
        {
            CheckFreeSide(result.ColumnPotentials, result.RowOfColumn, "column", compare, violations);
        }
        else
        {
            CheckFreeSide(result.RowPotentials, result.ColumnOfRow, "row", compare, violations);
        }

        if (!compare.AreEqual(total, result.TotalCost))
        {
            violations.Add(CertificateViolationKind.Value, $"The assigned cells cost {total}, but the result reports {result.TotalCost}.", [], []);
        }

        return violations.ToResult(CertificateClaim.Optimal);
    }

    /// <summary>Checks that every assigned line points back to it, and that every line of the smaller side is assigned.</summary>
    private static void CheckOneToOne(
        IReadOnlyList<int> partnerOf,
        IReadOnlyList<int> partnerBack,
        string line,
        string other,
        bool mustAssign,
        Func<int, AssignmentCell> cellOf,
        Violations<int, AssignmentCell> violations)
    {
        for (var k = 0; k < partnerOf.Count; k++)
        {
            var partner = partnerOf[k];
            if (partner < 0)
            {
                if (mustAssign)
                {
                    violations.Add(CertificateViolationKind.Value, $"The {line} {k} is not assigned, but every {line} must be.", [], []);
                }
            }
            else if (partner >= partnerBack.Count || partnerBack[partner] != k)
            {
                violations.Add(CertificateViolationKind.SharedVertex, $"The {line} {k} is assigned the {other} {partner}, which is not assigned back to it.", [], [cellOf(k)]);
            }
        }
    }

    /// <summary>Checks the potentials of the side that may have unassigned lines: at most zero, and zero where unassigned.</summary>
    private static void CheckFreeSide<TCost>(
        IReadOnlyList<TCost> potentials, IReadOnlyList<int> partnerOf, string line, CostTolerance<TCost> compare, Violations<int, AssignmentCell> violations)
        where TCost : INumber<TCost>
    {
        for (var k = 0; k < potentials.Count; k++)
        {
            if (!compare.LessOrEqual(potentials[k], TCost.Zero))
            {
                violations.Add(CertificateViolationKind.Potential, $"The {line} {k} has potential {potentials[k]}, above zero.", [], []);
            }
            else if (partnerOf[k] < 0 && !compare.AreEqual(potentials[k], TCost.Zero))
            {
                violations.Add(CertificateViolationKind.Potential, $"The unassigned {line} {k} has potential {potentials[k]}, not zero.", [], []);
            }
        }
    }
}
