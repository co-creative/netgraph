using System.Numerics;
using Net.Code.Graph.Core;

namespace Net.Code.Graph.UnitTests.Structures;

public sealed class RadixHeapTests
{
    [Test]
    public async Task Pops_like_a_comparison_heap_for_every_supported_type()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            await Compare<int>(seed, random => random.Next(5));
            await Compare<long>(seed, random => random.NextInt64(1L << 40));
            await Compare<double>(seed, random => random.NextDouble() * Math.Pow(10, random.Next(-5, 5)));
            await Compare<double>(seed, random => random.Next(4));
            await Compare<float>(seed, random => random.NextSingle());
            await Compare<uint>(seed, random => (uint)random.Next(1000));
            await Compare<ulong>(seed, random => (ulong)random.Next(1000));
            await Compare<short>(seed, random => (short)random.Next(3));
            await Compare<ushort>(seed, random => (ushort)random.Next(3));
            await Compare<byte>(seed, random => (byte)random.Next(2));
            await Compare<sbyte>(seed, random => (sbyte)random.Next(2));
        }
    }

    [Test]
    public async Task Types_without_a_bit_order_are_not_supported()
    {
        await Assert.That(RadixHeap<double>.IsSupported).IsTrue();
        await Assert.That(RadixHeap<decimal>.IsSupported).IsFalse();
        await Assert.That(RadixHeap<BigInteger>.IsSupported).IsFalse();
    }

    [Test]
    public async Task Extreme_keys_keep_their_order()
    {
        var heap = new RadixHeap<double>();
        double[] values = [double.PositiveInfinity, double.MaxValue, 1d, double.Epsilon, 0d];
        for (var i = 0; i < values.Length; i++)
        {
            heap.Push(i, values[i]);
        }

        var order = new List<int>();
        while (heap.TryPop(out var item))
        {
            order.Add(item);
        }

        await Assert.That(order).IsEquivalentTo([4, 3, 2, 1, 0], CollectionOrdering.Matching);
    }

    /// <summary>Pushes and pops as Dijkstra does: every priority is the last popped one plus something non-negative.</summary>
    private static async Task Compare<TCost>(int seed, Func<Random, TCost> step)
        where TCost : struct, INumber<TCost>, IMinMaxValue<TCost>
    {
        var random = new Random(seed);
        var radix = new RadixHeap<TCost>();
        var comparison = new ComparisonQueue<TCost>(16);
        var priorities = new List<TCost>();
        var last = TCost.Zero;
        var (popped, expected) = (new List<int>(), new List<int>());
        for (var i = 0; i < 2000; i++)
        {
            if (random.Next(5) < 3)
            {
                var add = step(random);
                var priority = last > TCost.MaxValue - add ? last : last + add;
                radix.Push(priorities.Count, priority);
                comparison.Push(priorities.Count, priority);
                priorities.Add(priority);
            }
            else
            {
                Pop();
            }
        }

        while (Pop())
        {
        }

        await Assert.That(popped.SequenceEqual(expected)).IsTrue().Because($"{typeof(TCost).Name}, seed {seed}");
        await Assert.That(popped.Count).IsEqualTo(priorities.Count);

        bool Pop()
        {
            var some = radix.TryPop(out var item);
            if (some != comparison.TryPop(out var other))
            {
                throw new InvalidOperationException("One queue is empty and the other is not.");
            }

            if (some)
            {
                popped.Add(item);
                expected.Add(other);
                last = priorities[other];
            }

            return some;
        }
    }
}
