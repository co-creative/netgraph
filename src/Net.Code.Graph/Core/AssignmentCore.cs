using System.Numerics;

namespace Net.Code.Graph.Core;

/// <summary>The Hungarian algorithm on a dense cost matrix.</summary>
internal static class AssignmentCore
{
    /// <summary>
    /// Assigns each of <paramref name="rows"/> rows a different one of <paramref name="columns"/> columns
    /// (<c>rows ≤ columns</c>) at minimum total cost, adding one row at a time along a shortest augmenting path over
    /// reduced costs. Returns the column of every row.
    /// </summary>
    /// <summary>
    /// Hungarian algorithm for <paramref name="rows"/> &lt;= <paramref name="columns"/>. Returns the column of every row
    /// and the dual potentials, with u[i] + v[j] &lt;= cost(i, j) everywhere, equality on assigned cells, v[j] &lt;= 0 for
    /// every column, and v[j] = 0 for every unassigned column (a column only gets a negative potential once a search
    /// visits it, and a visited column stays assigned).
    /// </summary>
    public static int[] Hungarian<TCost>(
        int rows, int columns, Func<int, int, TCost> cost, CancellationToken cancellationToken, out TCost[] rowPotentials, out TCost[] columnPotentials)
        where TCost : INumber<TCost>
    {
        // Index 0 is a virtual column that holds the row being added; real rows and columns are numbered from 1.
        var rowPotential = new TCost[rows + 1];
        var columnPotential = new TCost[columns + 1];
        var rowOfColumn = new int[columns + 1];
        var previous = new int[columns + 1];
        var slack = new TCost[columns + 1];
        var hasSlack = new bool[columns + 1];
        var used = new bool[columns + 1];
        Array.Fill(rowPotential, TCost.Zero);
        Array.Fill(columnPotential, TCost.Zero);

        for (var row = 1; row <= rows; row++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            rowOfColumn[0] = row;
            var column = 0;
            Array.Clear(hasSlack);
            Array.Clear(used);
            do
            {
                used[column] = true;
                var current = rowOfColumn[column];
                var delta = TCost.Zero;
                var next = -1;
                for (var j = 1; j <= columns; j++)
                {
                    if (used[j])
                    {
                        continue;
                    }

                    var reduced = checked(cost(current - 1, j - 1) - rowPotential[current] - columnPotential[j]);
                    if (!hasSlack[j] || reduced < slack[j])
                    {
                        slack[j] = reduced;
                        hasSlack[j] = true;
                        previous[j] = column;
                    }

                    if (next < 0 || slack[j] < delta)
                    {
                        delta = slack[j];
                        next = j;
                    }
                }

                for (var j = 0; j <= columns; j++)
                {
                    if (used[j])
                    {
                        rowPotential[rowOfColumn[j]] = checked(rowPotential[rowOfColumn[j]] + delta);
                        columnPotential[j] = checked(columnPotential[j] - delta);
                    }
                    else
                    {
                        slack[j] = checked(slack[j] - delta);
                    }
                }

                column = next;
            }
            while (rowOfColumn[column] != 0);

            // Flip the augmenting path back to the virtual column.
            do
            {
                var before = previous[column];
                rowOfColumn[column] = rowOfColumn[before];
                column = before;
            }
            while (column != 0);
        }

        var columnOfRow = new int[rows];
        for (var j = 1; j <= columns; j++)
        {
            if (rowOfColumn[j] != 0)
            {
                columnOfRow[rowOfColumn[j] - 1] = j - 1;
            }
        }

        rowPotentials = rowPotential[1..];
        columnPotentials = columnPotential[1..];
        return columnOfRow;
    }
}
