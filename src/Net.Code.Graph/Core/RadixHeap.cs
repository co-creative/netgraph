using System.Numerics;
using System.Runtime.CompilerServices;

namespace Net.Code.Graph.Core;

/// <summary>The priority queue of a Dijkstra search. Implemented by structs so the JIT specializes the search loop.</summary>
internal interface ISearchQueue<TCost>
{
    /// <summary>Adds a vertex.</summary>
    void Push(int item, TCost priority);

    /// <summary>Removes the vertex with the lowest priority; equal priorities come out in the order they were pushed.</summary>
    bool TryPop(out int item);
}

/// <summary>A <see cref="MinHeap{TPriority}"/> as search queue: any cost type, priorities in any order.</summary>
internal struct ComparisonQueue<TCost>(int capacity) : ISearchQueue<TCost>
    where TCost : struct, INumber<TCost>
{
    private MinHeap<TCost> _heap = new(capacity);

    public void Push(int item, TCost priority) => _heap.Push(item, priority);

    public bool TryPop(out int item) => _heap.TryPop(out item, out _);
}

/// <summary>
/// Monotone priority queue for non-negative priorities that are never lower than the last one popped, as in Dijkstra's
/// algorithm.
/// </summary>
/// <remarks>
/// An entry lies in the bucket of the highest bit in which its key differs from the last key popped; bucket 0 holds
/// the entries equal to it. When bucket 0 is empty, the entries of the lowest other bucket are dealt out again relative to
/// their minimum, and all land in lower buckets, so an entry moves at most once per bit and in practice a few times.
/// Equal keys always share a bucket, and buckets are emptied in the order they were filled, which makes ties first-in,
/// first-out like those of <see cref="MinHeap{TPriority}"/>.
/// </remarks>
internal struct RadixHeap<TCost> : ISearchQueue<TCost>
    where TCost : struct, INumber<TCost>
{
    private const int BucketCount = 65;

    private readonly Entry[]?[] _buckets = new Entry[]?[BucketCount];
    private readonly int[] _counts = new int[BucketCount];
    private ulong _filled; // Bit i is set when bucket i + 1 has entries.
    private ulong _last;
    private int _head; // The next entry of bucket 0.

    public RadixHeap()
    {
    }

    /// <summary>Whether the order of non-negative <typeparamref name="TCost"/> values is that of their bits.</summary>
    public static bool IsSupported =>
        typeof(TCost) == typeof(double) || typeof(TCost) == typeof(float)
        || typeof(TCost) == typeof(int) || typeof(TCost) == typeof(long)
        || typeof(TCost) == typeof(uint) || typeof(TCost) == typeof(ulong)
        || typeof(TCost) == typeof(short) || typeof(TCost) == typeof(ushort)
        || typeof(TCost) == typeof(byte) || typeof(TCost) == typeof(sbyte);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Push(int item, TCost priority) => Add(new Entry(Key(priority), item));

    public bool TryPop(out int item)
    {
        if (_head == _counts[0])
        {
            _head = 0;
            _counts[0] = 0;
            if (_filled == 0)
            {
                item = default;
                return false;
            }

            Redistribute();
        }

        item = _buckets[0]![_head++].Item;
        return true;
    }

    private void Redistribute()
    {
        var bucket = BitOperations.TrailingZeroCount(_filled) + 1;
        _filled &= _filled - 1;
        var entries = _buckets[bucket].AsSpan(0, _counts[bucket]);
        _counts[bucket] = 0;
        var smallest = ulong.MaxValue;
        foreach (ref readonly var entry in entries)
        {
            smallest = Math.Min(smallest, entry.Key);
        }

        _last = smallest;
        foreach (ref readonly var entry in entries)
        {
            Add(entry);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Add(Entry entry)
    {
        var bucket = 64 - BitOperations.LeadingZeroCount(entry.Key ^ _last);
        var entries = _buckets[bucket];
        var count = _counts[bucket];
        if (entries is null || count == entries.Length)
        {
            entries = Grow(bucket);
        }

        entries[count] = entry;
        _counts[bucket] = count + 1;
        if (bucket > 0)
        {
            _filled |= 1UL << (bucket - 1);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private readonly Entry[] Grow(int bucket)
    {
        Array.Resize(ref _buckets[bucket], Math.Max(8, 2 * (_buckets[bucket]?.Length ?? 0)));
        return _buckets[bucket]!;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Key(TCost priority) =>
        typeof(TCost) == typeof(double) ? BitConverter.DoubleToUInt64Bits((double)(object)priority)
        : typeof(TCost) == typeof(float) ? BitConverter.SingleToUInt32Bits((float)(object)priority)
        : ulong.CreateTruncating(priority);

    private readonly record struct Entry(ulong Key, int Item);
}
