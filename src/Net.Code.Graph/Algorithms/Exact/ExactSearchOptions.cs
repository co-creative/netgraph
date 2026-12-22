namespace Net.Code.Graph.Algorithms.Exact;

/// <summary>
/// The limits of an exact search for the answer to a hard problem.
/// </summary>
/// <remarks>
/// A search that reaches a limit stops and returns the best answer it has; it does not throw. Without limits, a search
/// runs until its answer is proved, which can take exponential time. Cancelling the token of a call is different: it
/// throws <see cref="OperationCanceledException"/> and gives no answer.
/// </remarks>
public sealed class ExactSearchOptions
{
    /// <summary>
    /// Gets how long the search may run, or <see langword="null"/> for no limit, the default. How far a search gets in
    /// a given time depends on the machine, so the answer can too; use <see cref="MaxSteps"/> for a repeatable one.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public TimeSpan? TimeLimit
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value.GetValueOrDefault(), TimeSpan.Zero, nameof(TimeLimit));
            field = value;
        }
    }

    /// <summary>
    /// Gets how many steps the search may take, or <see langword="null"/> for no limit, the default. A step is one
    /// partial answer the search looks at. With the same limit, the answer is the same on every run and machine.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public long? MaxSteps
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value.GetValueOrDefault(), nameof(MaxSteps));
            field = value;
        }
    }
}
