using System.Globalization;
using System.Text;

namespace Net.Code.Graph.Tool;

/// <summary>A cost matrix with named rows and columns, as <c>run assignment</c> reads it.</summary>
/// <param name="Rows">The row names, in file order.</param>
/// <param name="Columns">The column names, in file order.</param>
/// <param name="Costs">The cost of each row and column.</param>
internal sealed record CostMatrix(IReadOnlyList<string> Rows, IReadOnlyList<string> Columns, double[,] Costs);

/// <summary>
/// Reads a cost matrix from CSV (RFC 4180, comma-separated, numbers in the invariant culture): a header row whose first
/// cell is ignored and whose other cells name the columns, then a row per line, its name in the first cell.
/// </summary>
internal static class CostMatrixReader
{
    /// <summary>Reads a cost matrix.</summary>
    /// <exception cref="CostMatrixFormatException">
    /// The text is not CSV, or not a matrix: a cell is missing or not a finite number, a name is empty or repeated, or
    /// there are no rows or no columns. The message names the line, and the row and column of a bad cell.
    /// </exception>
    public static CostMatrix Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var records = Records(text).ToList();
        if (records.Count == 0)
        {
            throw new CostMatrixFormatException("The matrix is empty; its first line names the columns.", line: null);
        }

        var (headerLine, header) = records[0];
        string[] columns = [.. header.Skip(1)];
        if (columns.Length == 0)
        {
            throw new CostMatrixFormatException($"The header has no columns (line {headerLine}); list the column names after the first cell.", headerLine);
        }

        RequireUniqueNames(columns, "column", headerLine);
        if (records.Count == 1)
        {
            throw new CostMatrixFormatException("The matrix has no rows; add a line per row after the header.", line: null);
        }

        var rows = new string[records.Count - 1];
        var costs = new double[rows.Length, columns.Length];
        for (var row = 0; row < rows.Length; row++)
        {
            var (line, cells) = records[row + 1];
            rows[row] = cells[0];
            if (cells.Count - 1 > columns.Length)
            {
                throw new CostMatrixFormatException($"Row '{cells[0]}' has {cells.Count - 1} values, but the header names {columns.Length} columns (line {line}).", line);
            }

            for (var column = 0; column < columns.Length; column++)
            {
                if (column + 1 >= cells.Count)
                {
                    throw new CostMatrixFormatException($"Row '{cells[0]}' has no value for column '{columns[column]}' (line {line}).", line);
                }

                var cell = cells[column + 1];
                if (!double.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out var cost) || !double.IsFinite(cost))
                {
                    throw new CostMatrixFormatException($"The cell in row '{cells[0]}', column '{columns[column]}' is '{cell}', not a finite number (line {line}).", line);
                }

                costs[row, column] = cost;
            }
        }

        RequireUniqueNames(rows, "row", line: null);
        return new CostMatrix(rows, columns, costs);
    }

    private static void RequireUniqueNames(string[] names, string kind, int? line)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in names)
        {
            if (name.Length == 0)
            {
                throw new CostMatrixFormatException($"A {kind} has an empty name{(line is null ? string.Empty : $" (line {line})")}.", line);
            }

            if (!seen.Add(name))
            {
                throw new CostMatrixFormatException($"The {kind} name '{name}' appears twice{(line is null ? string.Empty : $" (line {line})")}.", line);
            }
        }
    }

    /// <summary>The records of the text with the line each starts on; empty lines are skipped.</summary>
    private static IEnumerable<(int Line, List<string> Cells)> Records(string text)
    {
        var line = 1;
        var position = 0;
        while (position < text.Length)
        {
            var start = line;
            var cells = new List<string>();
            var cell = new StringBuilder();
            var endOfRecord = false;
            while (!endOfRecord)
            {
                if (position < text.Length && text[position] == '"' && cell.Length == 0)
                {
                    position++;
                    while (true)
                    {
                        if (position >= text.Length)
                        {
                            throw new CostMatrixFormatException($"A quoted cell that starts on line {start} has no closing quote.", start);
                        }

                        var character = text[position++];
                        if (character == '"')
                        {
                            if (position < text.Length && text[position] == '"')
                            {
                                cell.Append('"');
                                position++;
                                continue;
                            }

                            break;
                        }

                        if (character == '\n')
                        {
                            line++;
                        }

                        cell.Append(character);
                    }
                }

                while (position < text.Length && text[position] is not (',' or '\n' or '\r'))
                {
                    cell.Append(text[position++]);
                }

                cells.Add(cell.ToString());
                cell.Clear();
                if (position < text.Length && text[position] == ',')
                {
                    position++;
                    continue;
                }

                if (position < text.Length && text[position] == '\r')
                {
                    position++;
                }

                if (position < text.Length && text[position] == '\n')
                {
                    position++;
                }

                line++;
                endOfRecord = true;
            }

            if (cells is not [""])
            {
                yield return (start, cells);
            }
        }
    }
}

/// <summary>A cost matrix that <see cref="CostMatrixReader"/> cannot read, with the line of the problem when there is one.</summary>
/// <param name="message">What is wrong, naming the row and column of a bad cell.</param>
/// <param name="line">The one-based line of the problem, or <see langword="null"/> when it concerns the whole matrix.</param>
internal sealed class CostMatrixFormatException(string message, int? line) : FormatException(message)
{
    /// <summary>Gets the one-based line of the problem, or <see langword="null"/>.</summary>
    public int? Line { get; } = line;
}
