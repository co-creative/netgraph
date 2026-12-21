using Net.Code.Graph.Algorithms.Verification;

namespace Net.Code.Graph.UnitTests.Algorithms.Verification;

public sealed class CostToleranceTests
{
    [Test]
    [Arguments(3, 3, true)]
    [Arguments(2, 3, true)]
    [Arguments(4, 3, false)]
    public async Task Integers_compare_exactly(int a, int b, bool expected)
    {
        var tolerance = new CostTolerance<int>(CostTolerance.Default);

        await Assert.That(tolerance.LessOrEqual(a, b)).IsEqualTo(expected);
    }

    [Test]
    public async Task Integers_ignore_the_tolerance()
    {
        var tolerance = new CostTolerance<long>(0.5);

        await Assert.That(tolerance.LessOrEqual(1_000_000_001L, 1_000_000_000L)).IsFalse();
        await Assert.That(tolerance.AreEqual(1_000_000_001L, 1_000_000_000L)).IsFalse();
    }

    [Test]
    public async Task Decimals_compare_exactly()
    {
        var tolerance = new CostTolerance<decimal>(CostTolerance.Default);

        await Assert.That(tolerance.LessOrEqual(0.1m + 0.2m, 0.3m)).IsTrue();
        await Assert.That(tolerance.LessOrEqual(0.3000000000000000000001m, 0.3m)).IsFalse();
        await Assert.That(tolerance.AreEqual(0.3000000000000000000001m, 0.3m)).IsFalse();
    }

    [Test]
    public async Task Doubles_accept_rounding_within_the_relative_tolerance()
    {
        var tolerance = new CostTolerance<double>(CostTolerance.Default);

        await Assert.That(tolerance.AreEqual(2.9999999999, 3.0)).IsTrue();
        await Assert.That(tolerance.LessOrEqual(0.1 + 0.2, 0.3)).IsTrue();
        await Assert.That(tolerance.LessOrEqual(1e12 + 100, 1e12)).IsTrue();
        await Assert.That(tolerance.LessOrEqual(1e12 + 10_000, 1e12)).IsFalse();
        await Assert.That(tolerance.LessOrEqual(3.001, 3.0)).IsFalse();
    }

    [Test]
    public async Task Small_doubles_use_an_absolute_floor_of_one()
    {
        var tolerance = new CostTolerance<double>(CostTolerance.Default);

        await Assert.That(tolerance.LessOrEqual(5e-10, 0)).IsTrue();
        await Assert.That(tolerance.LessOrEqual(5e-9, 0)).IsFalse();
    }

    [Test]
    public async Task Floats_and_halves_are_floating_point()
    {
        await Assert.That(new CostTolerance<float>(1e-3).AreEqual(1.0004f, 1f)).IsTrue();
        await Assert.That(new CostTolerance<Half>(1e-2).AreEqual((Half)1.004, (Half)1)).IsTrue();
        await Assert.That(new CostTolerance<float>(1e-6).AreEqual(1.01f, 1f)).IsFalse();
    }

    [Test]
    public async Task A_zero_tolerance_compares_doubles_exactly()
    {
        var tolerance = new CostTolerance<double>(0);

        await Assert.That(tolerance.LessOrEqual(0.1 + 0.2, 0.3)).IsFalse();
        await Assert.That(tolerance.LessOrEqual(0.3, 0.1 + 0.2)).IsTrue();
    }

    [Test]
    [Arguments(-1e-9)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public void Invalid_tolerances_are_rejected(double value) =>
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CostTolerance.Validate(value, "tolerance"));

    [Test]
    public async Task Verification_result_is_valid_exactly_when_there_are_no_violations()
    {
        var valid = new VerificationResult<string, int>(CertificateClaim.Optimal, []);
        var invalid = new VerificationResult<string, int>(
            CertificateClaim.Optimal,
            [new CertificateViolation<string, int>(CertificateViolationKind.EdgeConstraint, "edge 7 fails", ["a"], [7])]);

        await Assert.That(valid.IsValid).IsTrue();
        await Assert.That(valid.Violations).IsEmpty();
        await Assert.That(invalid.IsValid).IsFalse();
        var violation = await Assert.That(invalid.Violations).HasSingleItem();
        await Assert.That(violation.Kind).IsEqualTo(CertificateViolationKind.EdgeConstraint);
        await Assert.That(violation.Message).IsEqualTo("edge 7 fails");
        await Assert.That(violation.Vertices).IsEquivalentTo(["a"], CollectionOrdering.Matching);
        await Assert.That(violation.Edges).IsEquivalentTo([7], CollectionOrdering.Matching);
        await Assert.That(invalid.Claim).IsEqualTo(CertificateClaim.Optimal);
    }
}
