using Net.Code.Graph.Algorithms.Matching;
using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class AssignmentVerificationTests
{
    private static readonly int[,] Square =
    {
        { 82, -83, 69, 92 },
        { 77, 37, -49, 92 },
        { 11, 69, 5, -86 },
        { -8, 9, 98, 23 },
    };

    [Fact]
    public void A_square_matrix_with_negative_costs_is_proved_optimal()
    {
        var result = Assignment.Hungarian(Square);

        var verification = result.Verify(Square);

        Assert.True(verification.IsValid, verification.ToString());
        Assert.Equal(CertificateClaim.Optimal, verification.Claim);
    }

    [Fact]
    public void Potentials_are_exposed_and_bound_every_cell()
    {
        var result = Assignment.Hungarian(Square);

        Assert.Equal(4, result.RowPotentials.Count);
        Assert.Equal(4, result.ColumnPotentials.Count);
        for (var i = 0; i < 4; i++)
        {
            for (var j = 0; j < 4; j++)
            {
                Assert.True(result.RowPotentials[i] + result.ColumnPotentials[j] <= Square[i, j]);
            }

            Assert.Equal(Square[i, result.ColumnOfRow[i]], result.RowPotentials[i] + result.ColumnPotentials[result.ColumnOfRow[i]]);
        }

        // The duals prove the total: it equals the sum of all potentials.
        Assert.Equal(result.TotalCost, result.RowPotentials.Sum() + result.ColumnPotentials.Sum());
    }

    [Fact]
    public void More_columns_than_rows_gives_zero_potentials_to_unassigned_columns()
    {
        int[,] costs = { { 5, 1, 9 }, { 4, 8, 2 } };

        var result = Assignment.Hungarian(costs);

        Assert.Equal(0, result.ColumnPotentials[0]);
        Assert.All(result.ColumnPotentials, potential => Assert.True(potential <= 0));
        Assert.Equal(CertificateClaim.Optimal, AssertValid(result.Verify(costs)));
    }

    [Fact]
    public void More_rows_than_columns_gives_zero_potentials_to_unassigned_rows()
    {
        int[,] costs = { { 5, 4 }, { 1, 8 }, { 9, 2 } };

        var result = Assignment.Hungarian(costs);

        Assert.Equal(0, result.RowPotentials[0]);
        Assert.All(result.RowPotentials, potential => Assert.True(potential <= 0));
        Assert.Equal(CertificateClaim.Optimal, AssertValid(result.Verify(costs)));
    }

    [Fact]
    public void A_changed_matrix_with_a_cheaper_assignment_is_reported_on_a_cell()
    {
        var costs = (int[,])Square.Clone();
        var result = Assignment.Hungarian(costs);
        costs[0, 0] = -500;

        var verification = result.Verify(costs);

        var violation = Assert.Single(verification.Violations);
        Assert.Equal(CertificateViolationKind.Potential, violation.Kind);
        Assert.Equal([new AssignmentCell(0, 0)], violation.Edges);
    }

    [Fact]
    public void A_raised_assigned_cost_is_reported_as_not_tight()
    {
        var costs = (int[,])Square.Clone();
        var result = Assignment.Hungarian(costs);
        costs[0, result.ColumnOfRow[0]] += 1;

        var verification = result.Verify(costs);

        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.Potential && v.Edges.SequenceEqual([new AssignmentCell(0, result.ColumnOfRow[0])]));
        Assert.Contains(verification.Violations, v => v.Kind == CertificateViolationKind.Value);
    }

    [Fact]
    public void Tampered_potentials_and_assignments_are_reported()
    {
        int[,] costs = { { 1, 2 }, { 2, 1 } };
        var valid = new AssignmentResult<int>([0, 1], [0, 1], 2, 2, [1, 1], [0, 0]);
        var positiveColumn = new AssignmentResult<int>([0], [0, -1, -1], 1, 1, [0], [1, 0, 0]);
        var unassignedNonZero = new AssignmentResult<int>([0, 1, -1], [0, 1], 2, 2, [1, 1, -1], [0, 0]);
        var shared = new AssignmentResult<int>([0, 0], [0, -1], 2, 2, [1, 1], [0, 0]);

        Assert.True(valid.Verify(costs).IsValid);
        Assert.Contains(positiveColumn.Verify(new[,] { { 1, 2, 3 } }).Violations, v => v.Kind == CertificateViolationKind.Potential);
        Assert.Contains(unassignedNonZero.Verify(new[,] { { 1, 2 }, { 2, 1 }, { 5, 5 } }).Violations, v => v.Kind == CertificateViolationKind.Potential);
        Assert.Contains(shared.Verify(costs).Violations, v => v.Kind == CertificateViolationKind.SharedVertex);
    }

    [Fact]
    public void Floating_point_costs_are_verified_with_a_tolerance()
    {
        double[,] costs = { { 0.1, 0.2, 0.7 }, { 0.3, 0.1 + 0.2, 0.05 }, { 1e-9, 0.6, 0.3 } };

        Assert.Equal(CertificateClaim.Optimal, AssertValid(Assignment.Hungarian(costs).Verify(costs)));
    }

    [Fact]
    public void Arguments_are_validated()
    {
        var result = Assignment.Hungarian(Square);

        Assert.Throws<ArgumentNullException>(() => result.Verify(null!));
        Assert.Throws<ArgumentException>(() => result.Verify(new int[3, 4]));
        Assert.Throws<ArgumentOutOfRangeException>(() => result.Verify(Square, -1));
    }

    public static TheoryData<int> Seeds()
    {
        var data = new TheoryData<int>();
        for (var seed = 0; seed < 200; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Random_matrices_verify_and_their_potentials_are_normalised(int seed)
    {
        var random = new Random(seed);
        var (rows, columns) = (random.Next(0, 7), random.Next(0, 7));
        var costs = new long[rows, columns];
        var real = new double[rows, columns];
        for (var i = 0; i < rows; i++)
        {
            for (var j = 0; j < columns; j++)
            {
                costs[i, j] = random.Next(-20, 21);
                real[i, j] = random.NextDouble() - 0.5;
            }
        }

        var result = Assignment.Hungarian(costs);
        Assert.Equal(CertificateClaim.Optimal, AssertValid(result.Verify(costs)));
        Assert.Equal(CertificateClaim.Optimal, AssertValid(Assignment.Hungarian(real).Verify(real)));

        var (larger, assigned) = rows <= columns ? (result.ColumnPotentials, result.RowOfColumn) : (result.RowPotentials, result.ColumnOfRow);
        for (var k = 0; k < larger.Count; k++)
        {
            Assert.True(larger[k] <= 0);
            Assert.True(assigned[k] >= 0 || larger[k] == 0);
        }
    }

    private static CertificateClaim AssertValid<TVertex, TEdge>(VerificationResult<TVertex, TEdge> verification)
    {
        Assert.True(verification.IsValid, verification.ToString());
        return verification.Claim;
    }
}
