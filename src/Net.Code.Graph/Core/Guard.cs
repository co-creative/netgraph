using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Net.Code.Graph.Core;

/// <summary>
/// Argument checks for generic values. <see cref="ArgumentNullException.ThrowIfNull(object?, string?)"/> takes an
/// <see cref="object"/>, so a value-type argument is boxed on every call; this check compiles to nothing for value types.
/// </summary>
internal static class Guard
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NotNull<T>([NotNull] T value, [CallerArgumentExpression(nameof(value))] string? parameterName = null)
    {
        if (value is null)
        {
            Throw(parameterName);
        }
    }

    [DoesNotReturn]
    private static void Throw(string? parameterName) => throw new ArgumentNullException(parameterName);
}
