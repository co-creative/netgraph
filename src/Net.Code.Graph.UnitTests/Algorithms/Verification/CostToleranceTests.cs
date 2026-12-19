using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class CostToleranceTests
{
    [Theory]
    [InlineData(3, 3, true)]
    [InlineData(2, 3, true)]
    [InlineData(4, 3, false)]
    public void Integers_compare_exactly(int a, int b, bool expected)
    {
        var tolerance = new CostTolerance<int>(CostTolerance.Default);

        Assert.Equal(expected, tolerance.LessOrEqual(a, b));
    }

    [Fact]
    public void Integers_ignore_the_tolerance()
    {
        var tolerance = new CostTolerance<long>(0.5);

        Assert.False(tolerance.LessOrEqual(1_000_000_001L, 1_000_000_000L));
        Assert.False(tolerance.AreEqual(1_000_000_001L, 1_000_000_000L));
    }

    [Fact]
    public void Decimals_compare_exactly()
    {
        var tolerance = new CostTolerance<decimal>(CostTolerance.Default);

        Assert.True(tolerance.LessOrEqual(0.1m + 0.2m, 0.3m));
        Assert.False(tolerance.LessOrEqual(0.3000000000000000000001m, 0.3m));
        Assert.False(tolerance.AreEqual(0.3000000000000000000001m, 0.3m));
    }

    [Fact]
    public void Doubles_accept_rounding_within_the_relative_tolerance()
    {
        var tolerance = new CostTolerance<double>(CostTolerance.Default);

        Assert.True(tolerance.AreEqual(2.9999999999, 3.0));
        Assert.True(tolerance.LessOrEqual(0.1 + 0.2, 0.3));
        Assert.True(tolerance.LessOrEqual(1e12 + 100, 1e12));
        Assert.False(tolerance.LessOrEqual(1e12 + 10_000, 1e12));
        Assert.False(tolerance.LessOrEqual(3.001, 3.0));
    }

    [Fact]
    public void Small_doubles_use_an_absolute_floor_of_one()
    {
        var tolerance = new CostTolerance<double>(CostTolerance.Default);

        Assert.True(tolerance.LessOrEqual(5e-10, 0));
        Assert.False(tolerance.LessOrEqual(5e-9, 0));
    }

    [Fact]
    public void Floats_and_halves_are_floating_point()
    {
        Assert.True(new CostTolerance<float>(1e-3).AreEqual(1.0004f, 1f));
        Assert.True(new CostTolerance<Half>(1e-2).AreEqual((Half)1.004, (Half)1));
        Assert.False(new CostTolerance<float>(1e-6).AreEqual(1.01f, 1f));
    }

    [Fact]
    public void A_zero_tolerance_compares_doubles_exactly()
    {
        var tolerance = new CostTolerance<double>(0);

        Assert.False(tolerance.LessOrEqual(0.1 + 0.2, 0.3));
        Assert.True(tolerance.LessOrEqual(0.3, 0.1 + 0.2));
    }

    [Theory]
    [InlineData(-1e-9)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Invalid_tolerances_are_rejected(double value) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CostTolerance.Validate(value, "tolerance"));

    [Fact]
    public void Verification_result_is_valid_exactly_when_there_are_no_violations()
    {
        var valid = new VerificationResult<string, int>(CertificateClaim.Optimal, []);
        var invalid = new VerificationResult<string, int>(
            CertificateClaim.Optimal,
            [new CertificateViolation<string, int>(CertificateViolationKind.EdgeConstraint, "edge 7 fails", ["a"], [7])]);

        Assert.True(valid.IsValid);
        Assert.Empty(valid.Violations);
        Assert.False(invalid.IsValid);
        var violation = Assert.Single(invalid.Violations);
        Assert.Equal(CertificateViolationKind.EdgeConstraint, violation.Kind);
        Assert.Equal("edge 7 fails", violation.Message);
        Assert.Equal(["a"], violation.Vertices);
        Assert.Equal([7], violation.Edges);
        Assert.Equal(CertificateClaim.Optimal, invalid.Claim);
    }
}
