using System.Numerics;
using System.Runtime.CompilerServices;

namespace Net.Code.Graph.Core;

/// <summary>
/// Array-backed 4-ary min-heap of <c>int</c> items keyed by (priority, insertion sequence).
/// </summary>
/// <remarks>
/// Equal priorities come out in insertion order (FIFO), which makes every search that uses the heap
/// deterministic: ties between equally short paths are always broken the same way. Searches use lazy deletion
/// (push again on improvement, skip stale entries on pop) instead of decrease-key; with a 4-ary layout this is
/// the fastest general-purpose choice in practice. The sequence counter wraps after 2^32 pushes, which can only
/// reorder ties, never break correctness.
/// </remarks>
internal struct MinHeap<TPriority>
    where TPriority : INumber<TPriority>
{
    private Entry[] _entries;
    private int _count;
    private uint _sequence;

    public MinHeap(int capacity)
    {
        _entries = new Entry[Math.Max(capacity, 16)];
    }

    public readonly int Count => _count;

    /// <summary>Removes every item and restarts the insertion sequence, keeping the storage for reuse.</summary>
    public void Clear()
    {
        _count = 0;
        _sequence = 0;
    }

    public void Push(int item, TPriority priority) => Push(item, priority, _sequence++);

    /// <summary>Pushes with an explicit tie-break key: equal priorities pop in ascending <paramref name="sequence"/>.</summary>
    public void Push(int item, TPriority priority, uint sequence)
    {
        if (_count == _entries.Length)
        {
            Array.Resize(ref _entries, _entries.Length * 2);
        }

        var entry = new Entry(priority, sequence, item);
        var entries = _entries;
        var index = _count++;
        while (index > 0)
        {
            var parent = (index - 1) >> 2;
            if (!Less(entry, entries[parent]))
            {
                break;
            }

            entries[index] = entries[parent];
            index = parent;
        }

        entries[index] = entry;
    }

    /// <summary>Reads the smallest entry without removing it.</summary>
    public readonly bool TryPeek(out int item, out TPriority priority)
    {
        if (_count == 0)
        {
            item = default;
            priority = default!;
            return false;
        }

        item = _entries[0].Item;
        priority = _entries[0].Priority;
        return true;
    }

    public bool TryPop(out int item, out TPriority priority)
    {
        if (_count == 0)
        {
            item = default;
            priority = default!;
            return false;
        }

        var entries = _entries;
        item = entries[0].Item;
        priority = entries[0].Priority;

        var last = entries[--_count];
        if (_count > 0)
        {
            SiftDown(entries, last, _count);
        }

        return true;
    }

    private static void SiftDown(Entry[] entries, Entry entry, int count)
    {
        var index = 0;
        while (true)
        {
            var first = (index << 2) + 1;
            if (first >= count)
            {
                break;
            }

            var best = first;
            var end = Math.Min(first + 4, count);
            for (var child = first + 1; child < end; child++)
            {
                if (Less(entries[child], entries[best]))
                {
                    best = child;
                }
            }

            if (!Less(entries[best], entry))
            {
                break;
            }

            entries[index] = entries[best];
            index = best;
        }

        entries[index] = entry;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Less(in Entry a, in Entry b) =>
        a.Priority < b.Priority || (a.Priority == b.Priority && a.Sequence < b.Sequence);

    private readonly record struct Entry(TPriority Priority, uint Sequence, int Item);
}
