using System;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Glasswork.Backend;

internal static class TextHash
{
    private const ulong Seed = 0x9E3779B97F4A7C15UL;
    // The finalizer constants of splitmix64 (Steele, Lea and Flood, 2014).
    private const ulong MixMultiplier = 0xBF58476D1CE4E5B9UL;
    private const ulong FinalMultiplier = 0x94D049BB133111EBUL;
    private const int WordBytes = 8;
    private const int BitsPerByte = 8;

    public static ulong Compute(ReadOnlySpan<char> text)
    {
        var bytes = MemoryMarshal.AsBytes(text);
        var hash = Seed ^ Mix((ulong)bytes.Length);
        while (bytes.Length >= WordBytes)
        {
            hash = Mix(hash ^ BinaryPrimitives.ReadUInt64LittleEndian(bytes));
            bytes = bytes[WordBytes..];
        }

        if (bytes.Length > 0)
        {
            var tail = 0UL;
            for (var byteIndex = 0; byteIndex < bytes.Length; byteIndex++)
            {
                tail |= (ulong)bytes[byteIndex] << (BitsPerByte * byteIndex);
            }

            hash = Mix(hash ^ tail);
        }

        return Mix(hash);
    }

    public static ulong Mix(ulong value)
    {
        value ^= value >> 30;
        value *= MixMultiplier;
        value ^= value >> 27;
        value *= FinalMultiplier;
        value ^= value >> 31;
        return value;
    }
}
