namespace Net.Code.Graph.UnitTests.Algorithms;

public sealed class HungarianAssignmentTests
{
    [Test]
    public async Task Assigns_every_worker_a_job_at_the_lowest_total_cost()
    {
        int[,] costs =
        {
            { 82, 83, 69, 92 },
            { 77, 37, 49, 92 },
            { 11, 69, 5, 86 },
            { 8, 9, 98, 23 },
        };

        var result = Assignment.Hungarian(costs);

        await Assert.That(result.ColumnOfRow).IsEquivalentTo([2, 1, 0, 3], CollectionOrdering.Matching);
        await Assert.That(result.RowOfColumn).IsEquivalentTo([2, 1, 0, 3], CollectionOrdering.Matching);
        await Assert.That(result.TotalCost).IsEqualTo(140);
        await Assert.That(result.Count).IsEqualTo(4);
    }

    [Test]
    public async Task Solves_the_QuikGraph_example()
    {
        int[,] costs = { { 1, 2, 3 }, { 3, 3, 3 }, { 3, 3, 2 } };

        var result = Assignment.Hungarian(costs);

        await Assert.That(result.ColumnOfRow).IsEquivalentTo([0, 1, 2], CollectionOrdering.Matching);
        await Assert.That(result.TotalCost).IsEqualTo(6);
    }

    [Test]
    public async Task More_columns_than_rows_leaves_columns_unassigned()
    {
        int[,] costs = { { 5, 1, 9 }, { 4, 8, 2 } };

        var result = Assignment.Hungarian(costs);

        await Assert.That(result.ColumnOfRow).IsEquivalentTo([1, 2], CollectionOrdering.Matching);
        await Assert.That(result.RowOfColumn).IsEquivalentTo([-1, 0, 1], CollectionOrdering.Matching);
        await Assert.That(result.TotalCost).IsEqualTo(3);
    }

    [Test]
    public async Task More_rows_than_columns_leaves_rows_unassigned()
    {
        int[,] costs = { { 5, 4 }, { 1, 8 }, { 9, 2 } };

        var result = Assignment.Hungarian(costs);

        await Assert.That(result.ColumnOfRow).IsEquivalentTo([-1, 0, 1], CollectionOrdering.Matching);
        await Assert.That(result.RowOfColumn).IsEquivalentTo([1, 2], CollectionOrdering.Matching);
        await Assert.That(result.TotalCost).IsEqualTo(3);
    }

    [Test]
    public async Task Negative_and_fractional_costs_are_allowed()
    {
        double[,] costs = { { -1.5, 2 }, { 0.25, -3 } };

        var result = Assignment.Hungarian(costs);

        await Assert.That(result.ColumnOfRow).IsEquivalentTo([0, 1], CollectionOrdering.Matching);
        await Assert.That(result.TotalCost).IsEqualTo(-4.5);
    }

    [Test]
    public async Task Decimal_costs_are_supported()
    {
        decimal[,] costs = { { 1.1m, 0.1m }, { 0.2m, 5m } };

        await Assert.That(Assignment.Hungarian(costs).TotalCost).IsEqualTo(0.3m);
    }

    [Test]
    [Arguments(0, 0)]
    [Arguments(0, 3)]
    [Arguments(3, 0)]
    public async Task An_empty_matrix_assigns_nothing(int rows, int columns)
    {
        var result = Assignment.Hungarian(new int[rows, columns]);

        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.TotalCost).IsEqualTo(0);
        await Assert.That(result.ColumnOfRow.Count).IsEqualTo(rows);
        foreach (var column in result.ColumnOfRow)
        {
            await Assert.That(column).IsEqualTo(-1);
        }
        await Assert.That(result.RowOfColumn.Count).IsEqualTo(columns);
    }

    [Test]
    public void Invalid_input_is_rejected()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => Assignment.Hungarian<int>(null!));
        Assert.ThrowsExactly<ArgumentException>(() => Assignment.Hungarian(new[,] { { 1d, double.NaN } }));
        Assert.ThrowsExactly<ArgumentException>(() => Assignment.Hungarian(new[,] { { 1d, double.PositiveInfinity } }));
    }

    [Test]
    public void Overflow_throws()
    {
        int[,] costs = { { int.MaxValue, int.MaxValue }, { int.MaxValue, int.MaxValue } };

        Assert.ThrowsExactly<OverflowException>(() => Assignment.Hungarian(costs));
    }

    [Test]
    public async Task A_cancelled_token_stops_the_computation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsExactly<OperationCanceledException>(() => Assignment.Hungarian(new[,] { { 1 } }, cancellation.Token));
    }

    [Test]
    public async Task Result_lists_cannot_be_mutated_through_a_cast()
    {
        var result = Assignment.Hungarian(new[,] { { 1, 2 }, { 2, 1 } });

        await ReadOnlyAssert.Collection(result.ColumnOfRow);
        await ReadOnlyAssert.Collection(result.RowOfColumn);
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Agrees_with_trying_every_assignment(int seed)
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

        await Assert.That(result.TotalCost).IsEqualTo(BruteForce(costs));
        await Assert.That(result.Count).IsEqualTo(Math.Min(rows, columns));
        var used = new HashSet<int>();
        long total = 0;
        for (var r = 0; r < rows; r++)
        {
            var c = result.ColumnOfRow[r];
            if (c >= 0)
            {
                await Assert.That(used.Add(c)).IsTrue();
                await Assert.That(result.RowOfColumn[c]).IsEqualTo(r);
                total += costs[r, c];
            }
        }

        await Assert.That(result.TotalCost).IsEqualTo(total);
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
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
