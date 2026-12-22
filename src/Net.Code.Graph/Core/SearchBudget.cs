using System.Diagnostics;
using Net.Code.Graph.Algorithms.Exact;

namespace Net.Code.Graph.Core;

/// <summary>Counts the steps of an exact search against its limits, and throws when the search is cancelled.</summary>
internal sealed class SearchBudget(ExactSearchOptions? options, CancellationToken cancellationToken)
{
    private readonly long _start = Stopwatch.GetTimestamp();
    private readonly TimeSpan? _timeLimit = options?.TimeLimit;
    private long _stepsLeft = options?.MaxSteps ?? long.MaxValue;

    /// <summary>
    /// Whether the time is up. The heuristics that prepare a search ask this between units of optional work: they do not
    /// count as steps, so a search limited only by steps always starts from the same answer.
    /// </summary>
    public bool TimeIsUp()
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _timeLimit is { } limit && Stopwatch.GetElapsedTime(_start) >= limit;
    }

    /// <summary>Takes one step, or returns <see langword="false"/> when a limit is reached.</summary>
    public bool TryStep()
    {
        if (TimeIsUp() || _stepsLeft == 0)
        {
            _stepsLeft = 0;
            return false;
        }

        _stepsLeft--;
        return true;
    }
}
