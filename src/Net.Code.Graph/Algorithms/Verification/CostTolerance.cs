using System.Numerics;

namespace Net.Code.Graph.Algorithms.Verification;

/// <summary>Shared values for <see cref="CostTolerance{TCost}"/>.</summary>
internal static class CostTolerance
{
    /// <summary>The default relative tolerance for floating-point costs.</summary>
    public const double Default = 1e-9;

    /// <summary>Throws when <paramref name="tolerance"/> is negative or not finite.</summary>
    /// <param name="tolerance">The tolerance to check.</param>
    /// <param name="parameterName">The name of the caller's parameter.</param>
    /// <exception cref="ArgumentOutOfRangeException">The tolerance is negative, NaN or infinite.</exception>
    public static void Validate(double tolerance, string parameterName)
    {
        if (!double.IsFinite(tolerance) || tolerance < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, tolerance, "The tolerance must be a finite, non-negative number.");
        }
    }

    /// <summary>Adds two costs with overflow checking; returns <see langword="false"/> instead of throwing on overflow.</summary>
    public static bool TryAdd<TCost>(TCost a, TCost b, out TCost sum)
        where TCost : INumber<TCost>
    {
        try
        {
            sum = checked(a + b);
            return true;
        }
        catch (OverflowException)
        {
            sum = TCost.Zero;
            return false;
        }
    }
}

/// <summary>
/// Compares costs for the checkers: exactly for integer and decimal types, and with a relative tolerance for IEEE
/// floating-point types (<see cref="float"/>, <see cref="double"/>, <see cref="Half"/>), where a &lt;= b holds when
/// a - b &lt;= ε · max(1, |a|, |b|).
/// </summary>
/// <typeparam name="TCost">The cost type.</typeparam>
/// <param name="tolerance">The relative tolerance ε; ignored for exact types.</param>
internal readonly struct CostTolerance<TCost>(double tolerance)
    where TCost : INumber<TCost>
{
    private static readonly bool IsFloatingPoint = typeof(TCost).GetInterfaces().Any(type =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IFloatingPointIeee754<>));

    /// <summary>Determines whether <paramref name="a"/> is at most <paramref name="b"/>.</summary>
    public bool LessOrEqual(TCost a, TCost b)
    {
        if (a <= b)
        {
            return true;
        }

        if (!IsFloatingPoint)
        {
            return false;
        }

        var x = double.CreateSaturating(a);
        var y = double.CreateSaturating(b);
        return x - y <= tolerance * Math.Max(1d, Math.Max(Math.Abs(x), Math.Abs(y)));
    }

    /// <summary>Determines whether <paramref name="a"/> and <paramref name="b"/> are equal within the tolerance.</summary>
    public bool AreEqual(TCost a, TCost b) => LessOrEqual(a, b) && LessOrEqual(b, a);
}
