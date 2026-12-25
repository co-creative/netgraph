using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace Net.Code.Graph.Core;

/// <summary>Asks the processor to load memory that is needed soon.</summary>
internal static class Prefetch
{
    /// <summary>
    /// Starts loading an array element into the cache. Only a hint: it reads nothing the program can see, and does
    /// nothing on processors without the instruction.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static unsafe void Element<T>(T[] array, int index)
    {
        if (Sse.IsSupported && (uint)index < (uint)array.Length)
        {
            // The address may go stale when the collector moves the array; a prefetch of any address is harmless.
            Sse.Prefetch0(Unsafe.AsPointer(ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(array), index)));
        }
    }
}
