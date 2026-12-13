namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class HungarianAssignmentTests
{
    [Fact]
    public void Assigns_every_worker_a_job_at_the_lowest_total_cost()
    {
        int[,] costs =
        {
            { 82, 83, 69, 92 },
            { 77, 37, 49, 92 },
            { 11, 69, 5, 86 },
            { 8, 9, 98, 23 },
        };

        var result = Assignment.Hungarian(costs);

        Assert.Equal([2, 1, 0, 3], result.ColumnOfRow);
        Assert.Equal([2, 1, 0, 3], result.RowOfColumn);
        Assert.Equal(140, result.TotalCost);
        Assert.Equal(4, result.Count);
    }

    [Fact]
    public void Solves_the_QuikGraph_example()
    {
        int[,] costs = { { 1, 2, 3 }, { 3, 3, 3 }, { 3, 3, 2 } };

        var result = Assignment.Hungarian(costs);

        Assert.Equal([0, 1, 2], result.ColumnOfRow);
        Assert.Equal(6, result.TotalCost);
    }

    [Fact]
    public void More_columns_than_rows_leaves_columns_unassigned()
    {
        int[,] costs = { { 5, 1, 9 }, { 4, 8, 2 } };

        var result = Assignment.Hungarian(costs);

        Assert.Equal([1, 2], result.ColumnOfRow);
        Assert.Equal([-1, 0, 1], result.RowOfColumn);
        Assert.Equal(3, result.TotalCost);
    }

    [Fact]
    public void More_rows_than_columns_leaves_rows_unassigned()
    {
        int[,] costs = { { 5, 4 }, { 1, 8 }, { 9, 2 } };

        var result = Assignment.Hungarian(costs);

        Assert.Equal([-1, 0, 1], result.ColumnOfRow);
        Assert.Equal([1, 2], result.RowOfColumn);
        Assert.Equal(3, result.TotalCost);
    }

    [Fact]
    public void Negative_and_fractional_costs_are_allowed()
    {
        double[,] costs = { { -1.5, 2 }, { 0.25, -3 } };

        var result = Assignment.Hungarian(costs);

        Assert.Equal([0, 1], result.ColumnOfRow);
        Assert.Equal(-4.5, result.TotalCost);
    }

    [Fact]
    public void Decimal_costs_are_supported()
    {
        decimal[,] costs = { { 1.1m, 0.1m }, { 0.2m, 5m } };

        Assert.Equal(0.3m, Assignment.Hungarian(costs).TotalCost);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 3)]
    [InlineData(3, 0)]
    public void An_empty_matrix_assigns_nothing(int rows, int columns)
    {
        var result = Assignment.Hungarian(new int[rows, columns]);

        Assert.Equal(0, result.Count);
        Assert.Equal(0, result.TotalCost);
        Assert.Equal(rows, result.ColumnOfRow.Count);
        Assert.All(result.ColumnOfRow, column => Assert.Equal(-1, column));
        Assert.Equal(columns, result.RowOfColumn.Count);
    }

    [Fact]
    public void Invalid_input_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => Assignment.Hungarian<int>(null!));
        Assert.Throws<ArgumentException>(() => Assignment.Hungarian(new[,] { { 1d, double.NaN } }));
        Assert.Throws<ArgumentException>(() => Assignment.Hungarian(new[,] { { 1d, double.PositiveInfinity } }));
    }

    [Fact]
    public void Overflow_throws()
    {
        int[,] costs = { { int.MaxValue, int.MaxValue }, { int.MaxValue, int.MaxValue } };

        Assert.Throws<OverflowException>(() => Assignment.Hungarian(costs));
    }

    [Fact]
    public void A_cancelled_token_stops_the_computation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => Assignment.Hungarian(new[,] { { 1 } }, cancellation.Token));
    }

    [Fact]
    public void Result_lists_cannot_be_mutated_through_a_cast()
    {
        var result = Assignment.Hungarian(new[,] { { 1, 2 }, { 2, 1 } });

        ReadOnlyAssert.Collection(result.ColumnOfRow);
        ReadOnlyAssert.Collection(result.RowOfColumn);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Agrees_with_trying_every_assignment(int seed)
    {
        var random = new Random(seed);
        var rows = random.Next(1, 7);
        var columns = random.Next(1, 7);
        var costs = new long[rows, columns];
        for (var r = 0; r < rows; r++)
        {
            for (var c = 0; c < columns; c++)
            {
                costs[r, c] = random.Next(-20, 21) * (random.Next(4) == 0 ? 1_000_000_000L : 1);
            }
        }

        var result = Assignment.Hungarian(costs);

        Assert.Equal(BruteForce(costs), result.TotalCost);
        Assert.Equal(Math.Min(rows, columns), result.Count);
        var used = new HashSet<int>();
        long total = 0;
        for (var r = 0; r < rows; r++)
        {
            var c = result.ColumnOfRow[r];
            if (c >= 0)
            {
                Assert.True(used.Add(c));
                Assert.Equal(r, result.RowOfColumn[c]);
                total += costs[r, c];
            }
        }

        Assert.Equal(total, result.TotalCost);
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 300; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    private static long BruteForce(long[,] costs)
    {
        var rows = costs.GetLength(0);
        var columns = costs.GetLength(1);
        var transpose = rows > columns;
        var (small, large) = transpose ? (columns, rows) : (rows, columns);
        var best = long.MaxValue;
        var used = new bool[large];
        Search(0, 0);
        return best;

        void Search(int index, long cost)
        {
            if (index == small)
            {
                best = Math.Min(best, cost);
                return;
            }

            for (var other = 0; other < large; other++)
            {
                if (!used[other])
                {
                    used[other] = true;
                    Search(index + 1, cost + (transpose ? costs[other, index] : costs[index, other]));
                    used[other] = false;
                }
            }
        }
    }
}
