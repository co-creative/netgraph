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

    [Test]
    public async Task A_square_matrix_with_negative_costs_is_proved_optimal()
    {
        var result = Assignment.Hungarian(Square);

        var verification = result.Verify(Square);

        await Assert.That(verification.IsValid).IsTrue();
        await Assert.That(verification.Claim).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public async Task Potentials_are_exposed_and_bound_every_cell()
    {
        var result = Assignment.Hungarian(Square);

        await Assert.That(result.RowPotentials.Count).IsEqualTo(4);
        await Assert.That(result.ColumnPotentials.Count).IsEqualTo(4);
        for (var i = 0; i < 4; i++)
        {
            for (var j = 0; j < 4; j++)
            {
                await Assert.That(result.RowPotentials[i] + result.ColumnPotentials[j] <= Square[i, j]).IsTrue();
            }

            await Assert.That(result.RowPotentials[i] + result.ColumnPotentials[result.ColumnOfRow[i]]).IsEqualTo(Square[i, result.ColumnOfRow[i]]);
        }

        // The duals prove the total: it equals the sum of all potentials.
        await Assert.That(result.RowPotentials.Sum() + result.ColumnPotentials.Sum()).IsEqualTo(result.TotalCost);
    }

    [Test]
    public async Task More_columns_than_rows_gives_zero_potentials_to_unassigned_columns()
    {
        int[,] costs = { { 5, 1, 9 }, { 4, 8, 2 } };

        var result = Assignment.Hungarian(costs);

        await Assert.That(result.ColumnPotentials[0]).IsEqualTo(0);
        foreach (var potential in result.ColumnPotentials)
        {
            await Assert.That(potential <= 0).IsTrue();
        }
        await Assert.That(AssertValid(result.Verify(costs))).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public async Task More_rows_than_columns_gives_zero_potentials_to_unassigned_rows()
    {
        int[,] costs = { { 5, 4 }, { 1, 8 }, { 9, 2 } };

        var result = Assignment.Hungarian(costs);

        await Assert.That(result.RowPotentials[0]).IsEqualTo(0);
        foreach (var potential in result.RowPotentials)
        {
            await Assert.That(potential <= 0).IsTrue();
        }
        await Assert.That(AssertValid(result.Verify(costs))).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public async Task A_changed_matrix_with_a_cheaper_assignment_is_reported_on_a_cell()
    {
        var costs = (int[,])Square.Clone();
        var result = Assignment.Hungarian(costs);
        costs[0, 0] = -500;

        var verification = result.Verify(costs);

        var violation = await Assert.That(verification.Violations).HasSingleItem();
        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.Potential);
        await Assert.That(violation.Edges).IsEquivalentTo([new AssignmentCell(0, 0)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_raised_assigned_cost_is_reported_as_not_tight()
    {
        var costs = (int[,])Square.Clone();
        var result = Assignment.Hungarian(costs);
        costs[0, result.ColumnOfRow[0]] += 1;

        var verification = result.Verify(costs);

        await Assert.That(verification.Violations).Contains(v => v.Kind == CertificateViolationKind.Potential && v.Edges.SequenceEqual([new AssignmentCell(0, result.ColumnOfRow[0])]));
        await Assert.That(verification.Violations).Contains(v => v.Kind == CertificateViolationKind.Value);
    }

    [Test]
    public async Task Tampered_potentials_and_assignments_are_reported()
    {
        int[,] costs = { { 1, 2 }, { 2, 1 } };
        var valid = new AssignmentResult<int>([0, 1], [0, 1], 2, 2, [1, 1], [0, 0]);
        var positiveColumn = new AssignmentResult<int>([0], [0, -1, -1], 1, 1, [0], [1, 0, 0]);
        var unassignedNonZero = new AssignmentResult<int>([0, 1, -1], [0, 1], 2, 2, [1, 1, -1], [0, 0]);
        var shared = new AssignmentResult<int>([0, 0], [0, -1], 2, 2, [1, 1], [0, 0]);

        await Assert.That(valid.Verify(costs).IsValid).IsTrue();
        await Assert.That(positiveColumn.Verify(new[,] { { 1, 2, 3 } }).Violations).Contains(v => v.Kind == CertificateViolationKind.Potential);
        await Assert.That(unassignedNonZero.Verify(new[,] { { 1, 2 }, { 2, 1 }, { 5, 5 } }).Violations).Contains(v => v.Kind == CertificateViolationKind.Potential);
        await Assert.That(shared.Verify(costs).Violations).Contains(v => v.Kind == CertificateViolationKind.SharedVertex);
    }

    [Test]
    public async Task Floating_point_costs_are_verified_with_a_tolerance()
    {
        double[,] costs = { { 0.1, 0.2, 0.7 }, { 0.3, 0.1 + 0.2, 0.05 }, { 1e-9, 0.6, 0.3 } };

        await Assert.That(AssertValid(Assignment.Hungarian(costs).Verify(costs))).IsEqualTo(CertificateClaim.Optimal);
    }

    [Test]
    public void Arguments_are_validated()
    {
        var result = Assignment.Hungarian(Square);

        Assert.ThrowsExactly<ArgumentNullException>(() => result.Verify(null!));
        Assert.ThrowsExactly<ArgumentException>(() => result.Verify(new int[3, 4]));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => result.Verify(Square, -1));
    }

    public static List<int> Seeds()
    {
        var data = new List<int>();
        for (var seed = 0; seed < 200; seed++)
        {
            data.Add(seed);
        }

        return data;
    }

    [Test]
    [MethodDataSource(nameof(Seeds))]
    public async Task Random_matrices_verify_and_their_potentials_are_normalised(int seed)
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
        await Assert.That(AssertValid(result.Verify(costs))).IsEqualTo(CertificateClaim.Optimal);
        await Assert.That(AssertValid(Assignment.Hungarian(real).Verify(real))).IsEqualTo(CertificateClaim.Optimal);

        var (larger, assigned) = rows <= columns ? (result.ColumnPotentials, result.RowOfColumn) : (result.RowPotentials, result.ColumnOfRow);
        for (var k = 0; k < larger.Count; k++)
        {
            await Assert.That(larger[k] <= 0).IsTrue();
            await Assert.That(assigned[k] >= 0 || larger[k] == 0).IsTrue();
        }
    }

    private static async Task<CertificateClaim> AssertValid<TVertex, TEdge>(VerificationResult<TVertex, TEdge> verification)
    {
        await Assert.That(verification.IsValid).IsTrue();
        return verification.Claim;
    }
}
